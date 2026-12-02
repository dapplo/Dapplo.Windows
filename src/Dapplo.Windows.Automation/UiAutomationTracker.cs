// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using Dapplo.Log;
using Dapplo.Windows.Automation.Interop;
using Dapplo.Windows.Common.Extensions;
using Dapplo.Windows.Common.Structs;
using Dapplo.Windows.Desktop;
using Dapplo.Windows.Enums;
using Dapplo.Windows.Structs;
using Dapplo.Windows.User32;
using Dapplo.Windows.User32.Enums;
using Dapplo.Windows.User32.Structs;

namespace Dapplo.Windows.Automation;

/// <summary>
///     Follows UI Automation elements (and text ranges) while they move: the content of the window scrolls, the window is moved or resized,
///     a list re-flows. Every tracked element reports its bounds when they change, e.g. so a drawing on an overlay stays on the element it marks.
/// </summary>
/// <remarks>
///     <para>
///     Every UI Automation call runs on one background MTA thread of the tracker, never on the caller's thread (UI Automation calls into the
///     own process from the UI thread can deadlock, and the COM objects must stay on the thread which made them). The values arrive on that
///     thread: marshal them to the UI thread, and don't block in OnNext, that stops the tracking of all elements of this tracker.
///     </para>
///     <para>
///     Changes are found three ways: a property changed event handler for the bounding rectangle and the offscreen state, where the provider
///     raises it; polling, as many providers don't raise it while content scrolls (Chromium, many Win32 lists): every tracked element is read
///     with one request per tick (one BuildUpdatedCache for both properties) and a value is only sent when something changed; and a WinEvent
///     hook for the window's process (EVENT_OBJECT_LOCATIONCHANGE of the window and its children, move/size and minimize), which triggers an
///     immediate read so a window move doesn't wait for the next tick. An element which didn't change for <see cref="IdleDelay"/> is read
///     every <see cref="IdlePollInterval"/> only, until the next change, event or WinEvent.
///     </para>
///     <para>
///     The visible part is clipped to the viewport of the nearest scrollable ancestor (the first one with a ScrollPattern, found once when
///     tracking starts, read again when the window's size changes) and to the window.
///     </para>
///     <para>
///     When the element is gone (UIA_E_ELEMENTNOTAVAILABLE, or its bounds became empty and it can't be found any more), it is searched once
///     by its runtime id below the window, then by the point in the middle of its last bounds; when that fails the observable completes.
///     It also completes when the window is minimized or closed, and when the tracker is disposed. Disposing a subscription or the tracker
///     removes the event handlers and the WinEvent hooks (on the tracker's thread).
///     </para>
/// </remarks>
public sealed class UiAutomationTracker : IDisposable
{
    private static readonly LogSource Log = new LogSource();

    /// <summary>
    ///     The default poll interval while elements change: 33 ms (30 Hz)
    /// </summary>
    public static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(33);

    /// <summary>
    ///     The default poll interval for an element which didn't change for <see cref="DefaultIdleDelay"/>: 250 ms
    /// </summary>
    public static readonly TimeSpan DefaultIdlePollInterval = TimeSpan.FromMilliseconds(250);

    /// <summary>
    ///     The default time without a change after which an element is polled at the idle interval: 3 seconds
    /// </summary>
    public static readonly TimeSpan DefaultIdleDelay = TimeSpan.FromSeconds(3);

    /// <summary>
    ///     The shortest time between two reads of an element because of an event, events which come faster are combined
    /// </summary>
    private static readonly TimeSpan EventSpacing = TimeSpan.FromMilliseconds(10);

    /// <summary>
    ///     How often an element with empty bounds is checked for existence (a search by runtime id)
    /// </summary>
    private static readonly TimeSpan EmptyCheckInterval = TimeSpan.FromSeconds(2);

    /// <summary>
    ///     The connection timeout of the UI Automation calls
    /// </summary>
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(2);

    /// <summary>
    ///     The transaction timeout of the UI Automation calls: a hanging application stalls the tracker for at most this long per call
    /// </summary>
    private static readonly TimeSpan TransactionTimeout = TimeSpan.FromSeconds(1);

    /// <summary>
    ///     A guard for the walks up the tree
    /// </summary>
    private const int MaxWalkDepth = 64;

    private readonly ConcurrentQueue<Action> _work = new ConcurrentQueue<Action>();
    private readonly AutoResetEvent _wake = new AutoResetEvent(false);
    private readonly object _threadLock = new object();
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    // Only used on the tracker's thread
    private readonly List<TrackedTarget> _targets = new List<TrackedTarget>();
    private readonly Dictionary<IntPtr, WindowWatch> _windows = new Dictionary<IntPtr, WindowWatch>();
    private IUIAutomation _automation;
    private bool _automationFailed;
    private IUIAutomationCacheRequest _pollRequest;
    private IUIAutomationCacheRequest _walkRequest;
    private IUIAutomationTreeWalker _walker;

    private Thread _thread;
    private volatile bool _isDisposed;
    private int _trackedCount;

    /// <summary>
    ///     Create a tracker, its thread starts with the first subscription
    /// </summary>
    /// <param name="pollInterval">TimeSpan between two reads of an element which changes, default <see cref="DefaultPollInterval"/></param>
    /// <param name="idlePollInterval">TimeSpan between two reads of an element which didn't change for <paramref name="idleDelay"/>,
    ///     default <see cref="DefaultIdlePollInterval"/></param>
    /// <param name="idleDelay">TimeSpan without a change after which the idle interval is used, default <see cref="DefaultIdleDelay"/></param>
    public UiAutomationTracker(TimeSpan? pollInterval = null, TimeSpan? idlePollInterval = null, TimeSpan? idleDelay = null)
    {
        PollInterval = pollInterval ?? DefaultPollInterval;
        if (PollInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(pollInterval), pollInterval, "The poll interval must be positive.");
        }
        IdlePollInterval = idlePollInterval ?? DefaultIdlePollInterval;
        if (IdlePollInterval < PollInterval)
        {
            IdlePollInterval = PollInterval;
        }
        IdleDelay = idleDelay ?? DefaultIdleDelay;
        if (IdleDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(idleDelay), idleDelay, "The idle delay can't be negative.");
        }
    }

    /// <summary>
    ///     The time between two reads of an element which changes
    /// </summary>
    public TimeSpan PollInterval { get; }

    /// <summary>
    ///     The time between two reads of an element which didn't change for <see cref="IdleDelay"/>
    /// </summary>
    public TimeSpan IdlePollInterval { get; }

    /// <summary>
    ///     The time without a change after which an element is read at <see cref="IdlePollInterval"/>
    /// </summary>
    public TimeSpan IdleDelay { get; }

    /// <summary>
    ///     The number of subscriptions which are being tracked (or are about to start): it goes down when a subscription is disposed and its
    ///     handlers were removed, or when its observable completed
    /// </summary>
    public int TrackedCount => Volatile.Read(ref _trackedCount);

    /// <summary>
    ///     Follow the element of an area of <see cref="UiAutomationAreas.FindAreasAsync(IntPtr, int, int, TimeSpan?, TimeSpan?, System.Threading.CancellationToken)"/>.
    ///     The element is found by its <see cref="UiAutomationArea.RuntimeId"/>, or (without one, or when it no longer resolves) by the point in
    ///     the middle of the area: the element there, or the first one above it in the control view, whose bounds are the area's bounds (for an
    ///     area without runtime id, which the snapshot clipped to its parent, the first one which contains them).
    /// </summary>
    /// <param name="window">IntPtr with the handle of the window the area belongs to (the one given to FindAreasAsync)</param>
    /// <param name="area">UiAutomationArea</param>
    /// <returns>IObservable which starts with the current state when subscribed, sends a value when it changes, and completes when the element
    ///     is gone (or can't be found), the window is minimized or closed, or the tracker is disposed</returns>
    public IObservable<UiAutomationTrackedBounds> Track(IntPtr window, UiAutomationArea area)
    {
        if (area is null)
        {
            throw new ArgumentNullException(nameof(area));
        }
        var bounds = area.Bounds;
        var runtimeId = area.RuntimeIdNoCopy;
        return Create<UiAutomationTrackedBounds>(observer => new ElementTarget(observer, window, CenterOf(bounds), bounds, runtimeId));
    }

    /// <summary>
    ///     Follow the element at a point whose bounds are the expected bounds (the element at the point, or the first one above it in the
    ///     control view with these bounds; else the first one which contains them), see <see cref="Track(IntPtr, UiAutomationArea)"/>
    /// </summary>
    /// <param name="window">IntPtr with the handle of the window the element belongs to</param>
    /// <param name="screenPoint">NativePoint in screen pixels inside the element</param>
    /// <param name="expectedBounds">NativeRect with the bounds of the element, screen pixels</param>
    /// <returns>IObservable, see <see cref="Track(IntPtr, UiAutomationArea)"/></returns>
    public IObservable<UiAutomationTrackedBounds> Track(IntPtr window, NativePoint screenPoint, NativeRect expectedBounds)
        => Create<UiAutomationTrackedBounds>(observer => new ElementTarget(observer, window, screenPoint, expectedBounds, null));

    /// <summary>
    ///     Follow a text range: a word or a line of <see cref="UiAutomationText"/>, given by its bounds. The range from the character at the
    ///     left edge to the one at the right edge of the bounds, without whitespace at its ends (on the line in the vertical middle of the bounds) is taken from the TextPattern of the element at the
    ///     middle of the bounds or the first one above it which has one, its rectangles (GetBoundingRectangles) are read like the bounds of
    ///     an element. When the range is gone it is taken again at its last position, only when it still has the same text.
    /// </summary>
    /// <param name="window">IntPtr with the handle of the window the text belongs to</param>
    /// <param name="textBounds">NativeRect with the bounds of a word or of one line, screen pixels</param>
    /// <returns>IObservable which starts with the current state when subscribed, sends a value when it changes, and completes when the text
    ///     is gone (or can't be found), the window is minimized or closed, or the tracker is disposed</returns>
    public IObservable<UiAutomationTrackedText> TrackText(IntPtr window, NativeRect textBounds)
        => Create<UiAutomationTrackedText>(observer => new TextTarget(observer, window, textBounds));

    /// <summary>
    ///     Follow a word of <see cref="UiAutomationText"/>, see <see cref="TrackText(IntPtr, NativeRect)"/>
    /// </summary>
    public IObservable<UiAutomationTrackedText> TrackText(IntPtr window, UiAutomationTextWord word)
        => word is null ? throw new ArgumentNullException(nameof(word)) : TrackText(window, word.Bounds);

    /// <summary>
    ///     Follow a line of <see cref="UiAutomationText"/>, see <see cref="TrackText(IntPtr, NativeRect)"/>
    /// </summary>
    public IObservable<UiAutomationTrackedText> TrackText(IntPtr window, UiAutomationTextLine line)
        => line is null ? throw new ArgumentNullException(nameof(line)) : TrackText(window, line.Bounds);

    /// <summary>
    ///     Stop all tracking: the observables which are still subscribed complete, the event handlers and WinEvent hooks are removed and the
    ///     thread ends. Waits (up to 5 seconds) for that, unless it is called on the tracker's thread (from OnNext).
    /// </summary>
    public void Dispose()
    {
        Thread thread;
        lock (_threadLock)
        {
            if (_isDisposed)
            {
                return;
            }
            _isDisposed = true;
            thread = _thread;
        }
        _wake.Set();
        if (thread is not null && thread != Thread.CurrentThread)
        {
            thread.Join(TimeSpan.FromSeconds(5));
        }
    }

    private IObservable<T> Create<T>(Func<IObserver<T>, TrackedTarget> factory) =>
        Observable.Create<T>(observer =>
        {
            if (_isDisposed)
            {
                observer.OnError(new ObjectDisposedException(nameof(UiAutomationTracker)));
                return Disposable.Empty;
            }
            var target = factory(observer);
            target.Tracker = this;
            Interlocked.Increment(ref _trackedCount);
            if (!Post(() => Start(target)))
            {
                Interlocked.Decrement(ref _trackedCount);
                observer.OnError(new ObjectDisposedException(nameof(UiAutomationTracker)));
                return Disposable.Empty;
            }
            return Disposable.Create(() =>
            {
                target.IsUnsubscribed = true;
                Post(() => Close(target, false));
            });
        });

    /// <summary>
    ///     Run the action on the tracker's thread, start it when needed; false when the tracker is disposed
    /// </summary>
    private bool Post(Action action)
    {
        lock (_threadLock)
        {
            if (_isDisposed)
            {
                return false;
            }
            _work.Enqueue(action);
            if (_thread is null)
            {
                _thread = new Thread(Run)
                {
                    IsBackground = true,
                    Name = nameof(UiAutomationTracker)
                };
                _thread.SetApartmentState(ApartmentState.MTA);
                _thread.Start();
            }
        }
        _wake.Set();
        return true;
    }

    /// <summary>
    ///     Signal from any thread that the targets of the window should be read now
    /// </summary>
    private void Signal() => _wake.Set();

    private void Run()
    {
        try
        {
            while (true)
            {
                while (_work.TryDequeue(out var action))
                {
                    RunSafely(action);
                }
                if (_isDisposed)
                {
                    break;
                }
                var now = _clock.Elapsed;
                ApplySignals(now);
                TimeSpan? next = null;
                // A poll can't add targets (only work items do), it can close them
                for (var index = 0; index < _targets.Count; index++)
                {
                    var target = _targets[index];
                    if (!target.IsClosed && target.NextDue <= now)
                    {
                        try
                        {
                            Poll(target, now);
                        }
                        catch (Exception ex)
                        {
                            Log.Warn().WriteLine(ex, "UiAutomationTracker: reading a tracked element failed.");
                            target.NextDue = now + IdlePollInterval;
                        }
                    }
                    if (!target.IsClosed && (next is null || target.NextDue < next.Value))
                    {
                        next = target.NextDue;
                    }
                }
                _targets.RemoveAll(target => target.IsClosed);
                if (!_work.IsEmpty || _isDisposed)
                {
                    continue;
                }
                if (next is null)
                {
                    _wake.WaitOne();
                    continue;
                }
                var wait = next.Value - _clock.Elapsed;
                if (wait > TimeSpan.Zero)
                {
                    _wake.WaitOne((int)Math.Ceiling(wait.TotalMilliseconds));
                }
            }
        }
        finally
        {
            Shutdown();
        }
    }

    private static void RunSafely(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Log.Warn().WriteLine(ex, "UiAutomationTracker: a step failed.");
        }
    }

    /// <summary>
    ///     Apply the events which came in since the last loop: the affected targets are read soon and at the fast rate
    /// </summary>
    private void ApplySignals(TimeSpan now)
    {
        foreach (var watch in _windows.Values)
        {
            if (Interlocked.Exchange(ref watch.Pending, 0) == 0)
            {
                continue;
            }
            foreach (var target in _targets)
            {
                if (!target.IsClosed && ReferenceEquals(target.Window, watch))
                {
                    MarkChanged(target, now);
                }
            }
        }
        foreach (var target in _targets)
        {
            if (!target.IsClosed && Interlocked.Exchange(ref target.Pending, 0) != 0)
            {
                MarkChanged(target, now);
            }
        }
    }

    private static void MarkChanged(TrackedTarget target, TimeSpan now)
    {
        target.LastChange = now;
        var soon = target.LastRead + EventSpacing;
        if (soon < target.NextDue)
        {
            target.NextDue = soon;
        }
    }

    private void Start(TrackedTarget target)
    {
        if (target.IsUnsubscribed || target.IsClosed)
        {
            Close(target, false);
            return;
        }
        if (_isDisposed || !EnsureAutomation())
        {
            Close(target, true);
            return;
        }
        var watch = Watch(target.WindowHandle);
        if (watch is null)
        {
            Close(target, true);
            return;
        }
        target.Window = watch;
        _targets.Add(target);
        var now = _clock.Elapsed;
        if (!target.Resolve(this))
        {
            Log.Verbose().WriteLine("UiAutomationTracker: the element at {0} wasn't found in window 0x{1:X}.", target.ExpectedBounds, target.WindowHandle.ToInt64());
            Close(target, true);
            return;
        }
        target.LastChange = now;
        Poll(target, now);
    }

    private void Poll(TrackedTarget target, TimeSpan now)
    {
        target.LastRead = now;
        var watch = target.Window;
        var handle = watch.Handle;
        if (!User32Api.IsWindow(handle) || User32Api.IsIconic(handle))
        {
            Close(target, true);
            return;
        }
        var windowBounds = GetWindowBounds(handle);
        var result = target.Read(this, windowBounds, now);
        if (result == ReadResult.Gone)
        {
            if (!target.Refind(this))
            {
                Close(target, true);
                return;
            }
            target.LastChange = now;
            result = target.Read(this, windowBounds, now);
            if (result == ReadResult.Gone)
            {
                Close(target, true);
                return;
            }
        }
        if (result == ReadResult.Changed)
        {
            target.LastChange = now;
            if (!target.IsUnsubscribed)
            {
                try
                {
                    target.Emit();
                }
                catch (Exception ex)
                {
                    Log.Warn().WriteLine(ex, "UiAutomationTracker: a subscriber threw, its subscription ends.");
                    target.IsUnsubscribed = true;
                    Close(target, false);
                    return;
                }
            }
        }
        if (target.IsClosed)
        {
            return;
        }
        var interval = now - target.LastChange >= IdleDelay ? IdlePollInterval : PollInterval;
        target.NextDue = now + interval;
    }

    private void Close(TrackedTarget target, bool complete)
    {
        if (target.IsClosed)
        {
            return;
        }
        target.IsClosed = true;
        try
        {
            target.Release(this);
        }
        catch (Exception ex)
        {
            Log.Warn().WriteLine(ex, "UiAutomationTracker: releasing a tracked element failed.");
        }
        if (target.Window is not null)
        {
            Unwatch(target.Window);
            target.Window = null;
        }
        Interlocked.Decrement(ref _trackedCount);
        if (complete && !target.IsUnsubscribed)
        {
            try
            {
                target.Complete();
            }
            catch (Exception ex)
            {
                Log.Warn().WriteLine(ex, "UiAutomationTracker: a subscriber threw in OnCompleted.");
            }
        }
    }

    private void Shutdown()
    {
        // Start and stop requests which came in meanwhile: a start closes its target right away (the tracker is disposed)
        while (_work.TryDequeue(out var action))
        {
            RunSafely(action);
        }
        foreach (var target in _targets.ToArray())
        {
            Close(target, true);
        }
        _targets.Clear();
        foreach (var watch in new List<WindowWatch>(_windows.Values))
        {
            watch.RefCount = 1;
            Unwatch(watch);
        }
        UiAutomationScroller.Release(_walker);
        UiAutomationScroller.Release(_walkRequest);
        UiAutomationScroller.Release(_pollRequest);
        UiAutomationScroller.Release(_automation);
        _walker = null;
        _walkRequest = null;
        _pollRequest = null;
        _automation = null;
        // _wake isn't disposed: a late event handler or WinEvent may still signal it
    }

    private bool EnsureAutomation()
    {
        if (_automation is not null)
        {
            return true;
        }
        if (_automationFailed)
        {
            return false;
        }
        _automation = UiAutomationScroller.CreateAutomation(ConnectionTimeout, TransactionTimeout);
        if (_automation is not null
            && _automation.CreateCacheRequest(out _pollRequest) == UiaConstants.S_OK && _pollRequest is not null
            && _pollRequest.AddProperty(UiaConstants.BoundingRectanglePropertyId) == UiaConstants.S_OK
            && _pollRequest.AddProperty(UiaConstants.IsOffscreenPropertyId) == UiaConstants.S_OK
            // Only the cached values are needed, no reference to the live element
            && _pollRequest.put_AutomationElementMode(UiaConstants.AutomationElementModeNone) == UiaConstants.S_OK
            && _automation.CreateCacheRequest(out _walkRequest) == UiaConstants.S_OK && _walkRequest is not null
            && _walkRequest.AddProperty(UiaConstants.RuntimeIdPropertyId) == UiaConstants.S_OK
            && _walkRequest.AddProperty(UiaConstants.BoundingRectanglePropertyId) == UiaConstants.S_OK
            && _walkRequest.AddProperty(UiaConstants.NativeWindowHandlePropertyId) == UiaConstants.S_OK
            && _walkRequest.AddProperty(UiaConstants.IsScrollPatternAvailablePropertyId) == UiaConstants.S_OK
            && _walkRequest.AddProperty(UiaConstants.IsTextPatternAvailablePropertyId) == UiaConstants.S_OK
            && _automation.get_ControlViewWalker(out _walker) == UiaConstants.S_OK && _walker is not null)
        {
            return true;
        }
        _automationFailed = true;
        UiAutomationScroller.Release(_walker);
        UiAutomationScroller.Release(_walkRequest);
        UiAutomationScroller.Release(_pollRequest);
        UiAutomationScroller.Release(_automation);
        _walker = null;
        _walkRequest = null;
        _pollRequest = null;
        _automation = null;
        return false;
    }

    #region windows

    /// <summary>
    ///     The window of tracked elements: its element (the end of the walks, the root of the searches) and the WinEvent hooks
    /// </summary>
    private sealed class WindowWatch
    {
        public IntPtr Handle;
        public int RefCount;
        public IUIAutomationElement Element;
        public int[] RuntimeId;
        public IDisposable Hooks;

        /// <summary>
        ///     1 when a WinEvent came in since the last loop
        /// </summary>
        public int Pending;
    }

    private WindowWatch Watch(IntPtr handle)
    {
        if (_windows.TryGetValue(handle, out var watch))
        {
            watch.RefCount++;
            return watch;
        }
        if (handle == IntPtr.Zero || !User32Api.IsWindow(handle))
        {
            return null;
        }
        if (_automation.ElementFromHandleBuildCache(handle, _walkRequest, out var element) != UiaConstants.S_OK || element is null)
        {
            return null;
        }
        watch = new WindowWatch
        {
            Handle = handle,
            RefCount = 1,
            Element = element,
            RuntimeId = GetCachedRuntimeId(element)
        };
        watch.Hooks = HookWindow(watch);
        _windows[handle] = watch;
        return watch;
    }

    private void Unwatch(WindowWatch watch)
    {
        if (--watch.RefCount > 0)
        {
            return;
        }
        _windows.Remove(watch.Handle);
        try
        {
            watch.Hooks?.Dispose();
        }
        catch (Exception ex)
        {
            Log.Warn().WriteLine(ex, "UiAutomationTracker: removing the WinEvent hooks failed.");
        }
        watch.Hooks = null;
        UiAutomationScroller.Release(watch.Element);
        watch.Element = null;
    }

    /// <summary>
    ///     WinEvent hooks for the process of the window: a location change of the window or one of its children (many applications also
    ///     raise it while their content scrolls), the start and end of a move or resize and of a minimize. They only signal.
    /// </summary>
    private IDisposable HookWindow(WindowWatch watch)
    {
        User32Api.GetWindowThreadProcessId(watch.Handle, out var processId);
        var hooks = new CompositeDisposable();
        void OnWinEvent(WinEventInfo info)
        {
            if (info.ObjectIdentifier == ObjectIdentifiers.Caret || info.ObjectIdentifier == ObjectIdentifiers.Cursor)
            {
                return;
            }
            if (info.Handle != watch.Handle && !NativeMethods.IsChild(watch.Handle, info.Handle))
            {
                return;
            }
            if (Interlocked.Exchange(ref watch.Pending, 1) == 0)
            {
                Signal();
            }
        }
        void OnError(Exception ex) => Log.Warn().WriteLine(ex, "UiAutomationTracker: a WinEvent hook failed, only polling is used.");
        try
        {
            hooks.Add(WinEventHook.Create(WinEvents.EVENT_OBJECT_LOCATIONCHANGE, process: processId).Subscribe(OnWinEvent, OnError));
            hooks.Add(WinEventHook.Create(WinEvents.EVENT_SYSTEM_MOVESIZESTART, WinEvents.EVENT_SYSTEM_MINIMIZEEND, process: processId).Subscribe(OnWinEvent, OnError));
        }
        catch (Exception ex)
        {
            OnError(ex);
        }
        return hooks;
    }

    /// <summary>
    ///     The bounds of the window, empty when they can't be read
    /// </summary>
    private static NativeRect GetWindowBounds(IntPtr handle)
    {
        var windowInfo = WindowInfo.Create();
        return User32Api.GetWindowInfo(handle, ref windowInfo) ? windowInfo.Bounds : NativeRect.Empty;
    }

    #endregion

    #region finding elements

    private static int[] GetCachedRuntimeId(IUIAutomationElement element) =>
        element.GetCachedPropertyValue(UiaConstants.RuntimeIdPropertyId, out var value) == UiaConstants.S_OK ? value as int[] : null;

    /// <summary>
    ///     True for the element of the window: the end of the walks up
    /// </summary>
    private static bool IsWindowElement(WindowWatch watch, IUIAutomationElement element, int[] runtimeId)
    {
        if (watch.RuntimeId is not null && SameRuntimeId(runtimeId, watch.RuntimeId))
        {
            return true;
        }
        if (element.GetCachedPropertyValue(UiaConstants.NativeWindowHandlePropertyId, out var value) != UiaConstants.S_OK || value is not int handle)
        {
            return false;
        }
        // Window handles have 32 significant bits, also in a 64-bit process
        return handle != 0 && handle == unchecked((int)watch.Handle.ToInt64());
    }

    private static bool GetCachedBool(IUIAutomationElement element, int propertyId) =>
        element.GetCachedPropertyValue(propertyId, out var value) == UiaConstants.S_OK && value is bool flag && flag;

    private static NativeRect GetCachedBounds(IUIAutomationElement element) =>
        element.get_CachedBoundingRectangle(out var bounds) == UiaConstants.S_OK ? bounds : NativeRect.Empty;

    internal static bool SameRuntimeId(int[] first, int[] second)
    {
        if (first is null || second is null || first.Length != second.Length)
        {
            return false;
        }
        for (var index = 0; index < first.Length; index++)
        {
            if (first[index] != second[index])
            {
                return false;
            }
        }
        return true;
    }

    private static bool Contains(NativeRect outer, NativeRect inner) =>
        !outer.IsEmpty && inner.Left >= outer.Left && inner.Top >= outer.Top && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;

    internal static NativePoint CenterOf(NativeRect rect) => new NativePoint(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);

    /// <summary>
    ///     True when the point is on the window or one of its children (not covered by another window which takes the mouse)
    /// </summary>
    private static bool IsWindowAt(IntPtr windowHandle, NativePoint point)
    {
        var atPoint = NativeMethods.WindowFromPoint(point);
        return atPoint != IntPtr.Zero && (atPoint == windowHandle || NativeMethods.IsChild(windowHandle, atPoint));
    }

    /// <summary>
    ///     The parent in the control view, with the walk cache; null at the root
    /// </summary>
    private IUIAutomationElement GetParent(IUIAutomationElement element) =>
        _walker.GetParentElementBuildCache(element, _walkRequest, out var parent) == UiaConstants.S_OK ? parent : null;

    /// <summary>
    ///     The element at the point, or the first one above it in the control view which matches: the runtime id when given, else (or when
    ///     no element with the runtime id is on the way) bounds equal to the expected bounds; with allowContaining and without runtime id the
    ///     first element which contains the expected bounds. Only elements below the window count: the walk must reach the window's element.
    /// </summary>
    /// <param name="watch">WindowWatch of the window</param>
    /// <param name="point">NativePoint in screen pixels</param>
    /// <param name="expected">NativeRect with the expected bounds</param>
    /// <param name="runtimeId">int array with the runtime id, null for none</param>
    /// <param name="allowContaining">bool, see above</param>
    /// <param name="matchedById">true when the element has the runtime id</param>
    /// <returns>IUIAutomationElement with the walk cache, null when none matches</returns>
    private IUIAutomationElement FindByPoint(WindowWatch watch, NativePoint point, NativeRect expected, int[] runtimeId, bool allowContaining, out bool matchedById)
    {
        matchedById = false;
        if (!IsWindowAt(watch.Handle, point))
        {
            return null;
        }
        if (_automation.ElementFromPointBuildCache(point, _walkRequest, out var current) != UiaConstants.S_OK || current is null)
        {
            return null;
        }
        IUIAutomationElement match = null;
        var byId = false;
        var belowWindow = false;
        for (var depth = 0; depth < MaxWalkDepth && current is not null; depth++)
        {
            var currentId = GetCachedRuntimeId(current);
            var bounds = GetCachedBounds(current);
            var isMatch = false;
            if (!byId && runtimeId is not null && SameRuntimeId(currentId, runtimeId))
            {
                UiAutomationScroller.Release(match);
                match = current;
                byId = true;
                isMatch = true;
            }
            else if (match is null && (bounds == expected || (allowContaining && runtimeId is null && Contains(bounds, expected))))
            {
                match = current;
                isMatch = true;
            }
            if (IsWindowElement(watch, current, currentId))
            {
                belowWindow = true;
                if (!isMatch)
                {
                    UiAutomationScroller.Release(current);
                }
                current = null;
                break;
            }
            var parent = GetParent(current);
            if (!isMatch)
            {
                UiAutomationScroller.Release(current);
            }
            current = parent;
        }
        // The walk ended at the depth guard: current is a reference which isn't the match
        UiAutomationScroller.Release(current);
        if (!belowWindow)
        {
            UiAutomationScroller.Release(match);
            return null;
        }
        matchedById = byId;
        return match;
    }

    /// <summary>
    ///     Search the element with the runtime id below the window (the window included)
    /// </summary>
    /// <returns>IUIAutomationElement with the walk cache, null when it isn't there</returns>
    private IUIAutomationElement FindByRuntimeId(WindowWatch watch, int[] runtimeId)
    {
        if (runtimeId is null || watch.Element is null)
        {
            return null;
        }
        if (_automation.CreatePropertyCondition(UiaConstants.RuntimeIdPropertyId, runtimeId, out var condition) != UiaConstants.S_OK || condition is null)
        {
            return null;
        }
        try
        {
            return watch.Element.FindFirstBuildCache(UiaConstants.TreeScopeSubtree, condition, _walkRequest, out var found) == UiaConstants.S_OK ? found : null;
        }
        finally
        {
            UiAutomationScroller.Release(condition);
        }
    }

    /// <summary>
    ///     The viewport of the nearest scrollable element: the element itself (includeSelf) or the first ancestor up to the window which has a
    ///     ScrollPattern
    /// </summary>
    private Viewport FindViewport(WindowWatch watch, IUIAutomationElement element, bool includeSelf, NativeRect windowBounds)
    {
        var current = includeSelf ? element : GetParent(element);
        try
        {
            for (var depth = 0; depth < MaxWalkDepth && current is not null; depth++)
            {
                var currentId = GetCachedRuntimeId(current);
                if (GetCachedBool(current, UiaConstants.IsScrollPatternAvailablePropertyId))
                {
                    var viewport = new Viewport(current, GetCachedBounds(current), windowBounds);
                    if (ReferenceEquals(current, element))
                    {
                        // The caller keeps its reference, the viewport doesn't release it
                        viewport.OwnsElement = false;
                    }
                    current = null;
                    return viewport;
                }
                if (IsWindowElement(watch, current, currentId))
                {
                    break;
                }
                var parent = GetParent(current);
                if (!ReferenceEquals(current, element))
                {
                    UiAutomationScroller.Release(current);
                }
                current = parent;
            }
            return null;
        }
        finally
        {
            if (current is not null && !ReferenceEquals(current, element))
            {
                UiAutomationScroller.Release(current);
            }
        }
    }

    /// <summary>
    ///     The viewport of a scrollable element, kept relative to the window: it moves with the window, and is read again when the window's
    ///     size changes
    /// </summary>
    private sealed class Viewport
    {
        private NativeRect _relative;
        private NativeSize _windowSize;

        public Viewport(IUIAutomationElement element, NativeRect bounds, NativeRect windowBounds)
        {
            Element = element;
            Store(bounds, windowBounds);
        }

        public IUIAutomationElement Element { get; private set; }

        public bool OwnsElement { get; set; } = true;

        private void Store(NativeRect bounds, NativeRect windowBounds)
        {
            _relative = bounds.IsEmpty ? NativeRect.Empty : bounds.Offset(-windowBounds.X, -windowBounds.Y);
            _windowSize = windowBounds.Size;
        }

        /// <summary>
        ///     The viewport in screen pixels, empty when unknown
        /// </summary>
        public NativeRect Get(NativeRect windowBounds)
        {
            if (windowBounds.Size != _windowSize && Element is not null)
            {
                if (Element.get_CurrentBoundingRectangle(out var bounds) == UiaConstants.S_OK)
                {
                    Store(bounds, windowBounds);
                }
                else
                {
                    _windowSize = windowBounds.Size;
                }
            }
            return _relative.IsEmpty ? NativeRect.Empty : _relative.Offset(windowBounds.X, windowBounds.Y);
        }

        public void Release()
        {
            if (OwnsElement)
            {
                UiAutomationScroller.Release(Element);
            }
            Element = null;
        }
    }

    /// <summary>
    ///     The visible part of the bounds: clipped to the viewport (when there is one) and the window
    /// </summary>
    private static NativeRect Clip(NativeRect bounds, Viewport viewport, NativeRect windowBounds)
    {
        if (bounds.IsEmpty)
        {
            return NativeRect.Empty;
        }
        var visible = windowBounds.IsEmpty ? bounds : bounds.Intersect(windowBounds);
        if (viewport is not null && !visible.IsEmpty)
        {
            var viewportBounds = viewport.Get(windowBounds);
            if (!viewportBounds.IsEmpty)
            {
                visible = visible.Intersect(viewportBounds);
            }
        }
        return visible.IsEmpty ? NativeRect.Empty : visible;
    }

    #endregion

    #region targets

    private enum ReadResult
    {
        Unchanged,
        Changed,
        Skipped,
        Gone
    }

    private abstract class TrackedTarget
    {
        protected TrackedTarget(IntPtr windowHandle, NativeRect expectedBounds)
        {
            WindowHandle = windowHandle;
            ExpectedBounds = expectedBounds;
        }

        public UiAutomationTracker Tracker;
        public IntPtr WindowHandle { get; }
        public NativeRect ExpectedBounds { get; protected set; }
        public WindowWatch Window;
        public volatile bool IsUnsubscribed;
        public bool IsClosed;
        public TimeSpan LastRead;
        public TimeSpan LastChange;
        public TimeSpan NextDue;

        /// <summary>
        ///     1 when a property changed event came in since the last loop
        /// </summary>
        public int Pending;

        public abstract bool Resolve(UiAutomationTracker tracker);
        public abstract bool Refind(UiAutomationTracker tracker);
        public abstract ReadResult Read(UiAutomationTracker tracker, NativeRect windowBounds, TimeSpan now);
        public abstract void Emit();
        public abstract void Complete();
        public abstract void Release(UiAutomationTracker tracker);
    }

    private sealed class ElementTarget : TrackedTarget
    {
        private readonly IObserver<UiAutomationTrackedBounds> _observer;
        private readonly NativePoint _point;
        private int[] _runtimeId;
        private IUIAutomationElement _element;
        private Viewport _viewport;
        private PropertyChangedHandler _handler;
        private UiAutomationTrackedBounds? _last;
        private TimeSpan _nextEmptyCheck;

        public ElementTarget(IObserver<UiAutomationTrackedBounds> observer, IntPtr windowHandle, NativePoint point, NativeRect expectedBounds, int[] runtimeId)
            : base(windowHandle, expectedBounds)
        {
            _observer = observer;
            _point = point;
            _runtimeId = runtimeId;
        }

        public override bool Resolve(UiAutomationTracker tracker)
        {
            var element = tracker.FindByPoint(Window, _point, ExpectedBounds, _runtimeId, true, out var matchedById);
            if (!matchedById && _runtimeId is not null)
            {
                // Something at the point has the bounds, the element with the runtime id is preferred (it may have moved since the snapshot)
                var byId = tracker.FindByRuntimeId(Window, _runtimeId);
                if (byId is not null)
                {
                    UiAutomationScroller.Release(element);
                    element = byId;
                }
            }
            return Attach(tracker, element);
        }

        public override bool Refind(UiAutomationTracker tracker)
        {
            Detach(tracker);
            var last = _last?.Bounds ?? ExpectedBounds;
            var element = tracker.FindByRuntimeId(Window, _runtimeId);
            if (element is null && !last.IsEmpty)
            {
                element = tracker.FindByPoint(Window, CenterOf(last), last, _runtimeId, false, out _);
            }
            Log.Verbose().WriteLine("UiAutomationTracker: the element at {0} is gone, found again: {1}", last, element is not null);
            return Attach(tracker, element);
        }

        private bool Attach(UiAutomationTracker tracker, IUIAutomationElement element)
        {
            if (element is null)
            {
                return false;
            }
            _element = element;
            _runtimeId = GetCachedRuntimeId(element) ?? _runtimeId;
            _viewport = tracker.FindViewport(Window, element, false, GetWindowBounds(Window.Handle));
            // Where the provider raises them; registering can fail, polling finds the changes too
            var handler = new PropertyChangedHandler(() =>
            {
                if (Interlocked.Exchange(ref Pending, 1) == 0)
                {
                    tracker.Signal();
                }
            });
            if (tracker._automation.AddPropertyChangedEventHandler(element, UiaConstants.TreeScopeElement, null, handler,
                    new[] { UiaConstants.BoundingRectanglePropertyId, UiaConstants.IsOffscreenPropertyId }) == UiaConstants.S_OK)
            {
                _handler = handler;
            }
            return true;
        }

        private void Detach(UiAutomationTracker tracker)
        {
            if (_handler is not null && _element is not null && tracker._automation is not null)
            {
                tracker._automation.RemovePropertyChangedEventHandler(_element, _handler);
            }
            _handler = null;
            _viewport?.Release();
            _viewport = null;
            UiAutomationScroller.Release(_element);
            _element = null;
        }

        public override ReadResult Read(UiAutomationTracker tracker, NativeRect windowBounds, TimeSpan now)
        {
            if (_element is null)
            {
                return ReadResult.Gone;
            }
            var hResult = _element.BuildUpdatedCache(tracker._pollRequest, out var updated);
            if (hResult != UiaConstants.S_OK || updated is null)
            {
                return UiaConstants.IsGone(hResult) ? ReadResult.Gone : ReadResult.Skipped;
            }
            NativeRect bounds;
            bool isOffscreen;
            try
            {
                bounds = GetCachedBounds(updated);
                isOffscreen = updated.get_CachedIsOffscreen(out var offscreen) == UiaConstants.S_OK && offscreen != 0;
            }
            finally
            {
                UiAutomationScroller.Release(updated);
            }
            if (bounds.IsEmpty)
            {
                // Some providers keep answering for a removed element, with empty bounds: check now and then if it is still there
                var wasEmpty = _last is { Bounds.IsEmpty: true };
                if ((!wasEmpty || now >= _nextEmptyCheck) && _runtimeId is not null)
                {
                    _nextEmptyCheck = now + EmptyCheckInterval;
                    var found = tracker.FindByRuntimeId(Window, _runtimeId);
                    if (found is null)
                    {
                        return ReadResult.Gone;
                    }
                    UiAutomationScroller.Release(found);
                }
            }
            var visible = isOffscreen ? NativeRect.Empty : Clip(bounds, _viewport, windowBounds);
            var value = new UiAutomationTrackedBounds(bounds, visible, isOffscreen);
            if (_last == value)
            {
                return ReadResult.Unchanged;
            }
            _last = value;
            if (!bounds.IsEmpty)
            {
                ExpectedBounds = bounds;
            }
            return ReadResult.Changed;
        }

        public override void Emit() => _observer.OnNext(_last.GetValueOrDefault());

        public override void Complete() => _observer.OnCompleted();

        public override void Release(UiAutomationTracker tracker) => Detach(tracker);
    }

    private sealed class TextTarget : TrackedTarget
    {
        private readonly IObserver<UiAutomationTrackedText> _observer;
        private IUIAutomationTextRange _range;
        private Viewport _viewport;
        private string _text;
        private UiAutomationTrackedText _last;

        public TextTarget(IObserver<UiAutomationTrackedText> observer, IntPtr windowHandle, NativeRect textBounds) : base(windowHandle, textBounds)
        {
            _observer = observer;
        }

        public override bool Resolve(UiAutomationTracker tracker) => Find(tracker, ExpectedBounds, null);

        public override bool Refind(UiAutomationTracker tracker)
        {
            Detach();
            var last = _last is { Bounds.IsEmpty: false } ? _last.Rectangles[0] : ExpectedBounds;
            var found = Find(tracker, last, _text);
            Log.Verbose().WriteLine("UiAutomationTracker: the text range at {0} is gone, found again: {1}", last, found);
            return found;
        }

        /// <summary>
        ///     Take the range from the first to the last character inside the bounds, from the TextPattern of the element at their middle or
        ///     the first one above it which has one
        /// </summary>
        private bool Find(UiAutomationTracker tracker, NativeRect bounds, string expectedText)
        {
            if (bounds.IsEmpty)
            {
                return false;
            }
            var center = CenterOf(bounds);
            var element = tracker.FindTextElement(Window, center);
            if (element is null)
            {
                return false;
            }
            IUIAutomationTextPattern pattern = null;
            IUIAutomationTextRange start = null;
            IUIAutomationTextRange end = null;
            try
            {
                if (element.GetCurrentPattern(UiaConstants.TextPatternId, out var patternObject) != UiaConstants.S_OK || patternObject is not IUIAutomationTextPattern textPattern)
                {
                    UiAutomationScroller.Release(patternObject);
                    return false;
                }
                pattern = textPattern;
                // Just inside the left and right edges, on the line in the vertical middle
                var inset = Math.Max(1, Math.Min(2, bounds.Width / 4));
                if (pattern.RangeFromPoint(new NativePoint(bounds.Left + inset, center.Y), out start) != UiaConstants.S_OK || start is null
                    || pattern.RangeFromPoint(new NativePoint(bounds.Right - inset, center.Y), out end) != UiaConstants.S_OK || end is null)
                {
                    return false;
                }
                // The characters at both points, the range from the first to the last one; the bounds of UiAutomationText words are an
                // estimate (a share of the run by characters), so an edge may be on the space next to the word: whitespace at the ends is cut
                if (start.ExpandToEnclosingUnit(TextUnit.Character) != UiaConstants.S_OK
                    || end.ExpandToEnclosingUnit(TextUnit.Character) != UiaConstants.S_OK
                    || start.MoveEndpointByRange(TextPatternRangeEndpoint.End, end, TextPatternRangeEndpoint.End) != UiaConstants.S_OK)
                {
                    return false;
                }
                if (start.GetText(-1, out var rawText) == UiaConstants.S_OK && !string.IsNullOrEmpty(rawText))
                {
                    var leading = rawText.Length - rawText.TrimStart().Length;
                    var trailing = rawText.Length - rawText.TrimEnd().Length;
                    if (leading < rawText.Length)
                    {
                        if (leading > 0)
                        {
                            start.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Character, leading, out _);
                        }
                        if (trailing > 0)
                        {
                            start.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, -trailing, out _);
                        }
                    }
                }
                if (start.CompareEndpoints(TextPatternRangeEndpoint.Start, start, TextPatternRangeEndpoint.End, out var order) != UiaConstants.S_OK)
                {
                    return false;
                }
                if (order >= 0)
                {
                    // Nothing between the points: take the word at the middle
                    UiAutomationScroller.Release(start);
                    start = null;
                    if (pattern.RangeFromPoint(center, out start) != UiaConstants.S_OK || start is null || start.ExpandToEnclosingUnit(TextUnit.Word) != UiaConstants.S_OK)
                    {
                        return false;
                    }
                }
                start.GetText(-1, out var text);
                text ??= string.Empty;
                if (expectedText is not null && text != expectedText)
                {
                    return false;
                }
                _text = text;
                _range = start;
                start = null;
                _viewport = tracker.FindViewport(Window, element, true, GetWindowBounds(Window.Handle));
                return true;
            }
            finally
            {
                UiAutomationScroller.Release(end);
                UiAutomationScroller.Release(start);
                UiAutomationScroller.Release(pattern);
                if (_viewport is null || !ReferenceEquals(_viewport.Element, element))
                {
                    UiAutomationScroller.Release(element);
                }
                else
                {
                    _viewport.OwnsElement = true;
                }
            }
        }

        private void Detach()
        {
            UiAutomationScroller.Release(_range);
            _range = null;
            _viewport?.Release();
            _viewport = null;
        }

        public override ReadResult Read(UiAutomationTracker tracker, NativeRect windowBounds, TimeSpan now)
        {
            if (_range is null)
            {
                return ReadResult.Gone;
            }
            var hResult = _range.GetBoundingRectangles(out var values);
            if (hResult != UiaConstants.S_OK)
            {
                return UiaConstants.IsGone(hResult) ? ReadResult.Gone : ReadResult.Skipped;
            }
            var rectangles = new List<NativeRect>();
            var visible = NativeRect.Empty;
            for (var index = 0; values is not null && index + 3 < values.Length; index += 4)
            {
                var rectangle = new NativeRect((int)Math.Round(values[index]), (int)Math.Round(values[index + 1]),
                    (int)Math.Round(values[index + 2]), (int)Math.Round(values[index + 3]));
                if (rectangle.IsEmpty)
                {
                    continue;
                }
                rectangles.Add(rectangle);
                visible = visible.Union(Clip(rectangle, _viewport, windowBounds));
            }
            var value = new UiAutomationTrackedText(_text, rectangles, visible);
            if (value.Equals(_last))
            {
                return ReadResult.Unchanged;
            }
            _last = value;
            if (!value.Bounds.IsEmpty)
            {
                ExpectedBounds = value.Bounds;
            }
            return ReadResult.Changed;
        }

        public override void Emit() => _observer.OnNext(_last);

        public override void Complete() => _observer.OnCompleted();

        public override void Release(UiAutomationTracker tracker) => Detach();
    }

    /// <summary>
    ///     The element at the point or the first one above it (below the window) which has a TextPattern
    /// </summary>
    private IUIAutomationElement FindTextElement(WindowWatch watch, NativePoint point)
    {
        if (!IsWindowAt(watch.Handle, point) || _automation.ElementFromPointBuildCache(point, _walkRequest, out var current) != UiaConstants.S_OK)
        {
            return null;
        }
        try
        {
            for (var depth = 0; depth < MaxWalkDepth && current is not null; depth++)
            {
                if (GetCachedBool(current, UiaConstants.IsTextPatternAvailablePropertyId))
                {
                    var found = current;
                    current = null;
                    return found;
                }
                if (IsWindowElement(watch, current, GetCachedRuntimeId(current)))
                {
                    return null;
                }
                var parent = GetParent(current);
                UiAutomationScroller.Release(current);
                current = parent;
            }
            return null;
        }
        finally
        {
            UiAutomationScroller.Release(current);
        }
    }

    #endregion
}
