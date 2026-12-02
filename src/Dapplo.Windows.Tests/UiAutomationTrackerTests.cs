// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Dapplo.Log;
using Dapplo.Log.XUnit;
using Dapplo.Windows.Automation;
using Dapplo.Windows.Common.Extensions;
using Dapplo.Windows.Common.Structs;
using Xunit;
using WpfWindows = System.Windows;

namespace Dapplo.Windows.Tests;

/// <summary>
///     A WPF window with a ScrollViewer which holds a button and a read-only TextBox, with room to scroll them out of view
/// </summary>
internal sealed class TrackerTestWindow : ScrollTestWindow
{
    public const string TrackedText = "Tracked words here";
    private WpfWindows.Window _window;
    private Dispatcher _dispatcher;
    private ScrollViewer _scrollViewer;
    private StackPanel _panel;
    private Button _target;
    private TextBox _textBox;

    public TrackerTestWindow() : base(nameof(TrackerTestWindow), start: false)
    {
        Start();
    }

    protected override void Run()
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        _target = new Button { Content = "Target", Width = 120, Height = 40, Margin = new WpfWindows.Thickness(10), HorizontalAlignment = WpfWindows.HorizontalAlignment.Left };
        AutomationProperties.SetName(_target, "Target");
        _textBox = new TextBox { Text = TrackedText, IsReadOnly = true, Width = 220, Margin = new WpfWindows.Thickness(10), HorizontalAlignment = WpfWindows.HorizontalAlignment.Left };
        _panel = new StackPanel();
        _panel.Children.Add(new Border { Height = 80 });
        _panel.Children.Add(_target);
        _panel.Children.Add(_textBox);
        _panel.Children.Add(new Border { Height = 1200 });
        _scrollViewer = new ScrollViewer { Content = _panel, Height = 220, VerticalScrollBarVisibility = ScrollBarVisibility.Visible, VerticalAlignment = WpfWindows.VerticalAlignment.Top };
        _window = new WpfWindows.Window
        {
            Title = "Dapplo.Windows UI Automation tracker test",
            Left = 180,
            Top = 150,
            Width = 420,
            Height = 320,
            Topmost = true,
            ShowInTaskbar = false,
            Content = _scrollViewer
        };
        _window.Loaded += (_, _) => _dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
        {
            WindowHandle = new WpfWindows.Interop.WindowInteropHelper(_window).Handle;
            ScrollingHandle = WindowHandle;
            SignalReady();
        }));
        _window.Closed += (_, _) => _dispatcher.InvokeShutdown();
        _window.Show();
        Dispatcher.Run();
    }

    private static NativeRect ScreenBoundsOf(WpfWindows.FrameworkElement element)
    {
        var topLeft = element.PointToScreen(new WpfWindows.Point(0, 0));
        var bottomRight = element.PointToScreen(new WpfWindows.Point(element.ActualWidth, element.ActualHeight));
        return new NativeRect((int)Math.Round(topLeft.X), (int)Math.Round(topLeft.Y), (int)Math.Round(bottomRight.X - topLeft.X), (int)Math.Round(bottomRight.Y - topLeft.Y));
    }

    /// <summary>The button in screen coordinates</summary>
    public NativeRect TargetBounds => Invoke(() => ScreenBoundsOf(_target));

    /// <summary>The TextBox in screen coordinates</summary>
    public NativeRect TextBoxBounds => Invoke(() => ScreenBoundsOf(_textBox));

    public override NativeRect ScrollingBounds => Invoke(() => ScreenBoundsOf(_scrollViewer));

    /// <summary>Scroll the ScrollViewer to the offset (device independent pixels) and wait for the layout</summary>
    public void ScrollTo(double offset) => Invoke(() =>
    {
        _scrollViewer.ScrollToVerticalOffset(offset);
        _scrollViewer.UpdateLayout();
        return true;
    });

    /// <summary>Move the window by device independent pixels</summary>
    public void MoveBy(double dx, double dy) => Invoke(() =>
    {
        _window.Left += dx;
        _window.Top += dy;
        _window.UpdateLayout();
        return true;
    });

    /// <summary>Remove the button from the window</summary>
    public void RemoveTarget() => Invoke(() =>
    {
        _panel.Children.Remove(_target);
        _panel.UpdateLayout();
        return true;
    });

    public override T Invoke<T>(Func<T> func) => _dispatcher.Invoke(func);

    public override void Close() => _dispatcher.Invoke(_window.Close);
}

/// <summary>
///     Collects the values of an observable, the tests wait on conditions with a timeout
/// </summary>
internal sealed class Recorder<T> : IObserver<T>
{
    private readonly object _lock = new();
    private readonly List<T> _values = new();
    private bool _isCompleted;
    private Exception _error;

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _values.Count;
            }
        }
    }

    public bool IsCompleted
    {
        get
        {
            lock (_lock)
            {
                return _isCompleted;
            }
        }
    }

    public void OnNext(T value)
    {
        lock (_lock)
        {
            _values.Add(value);
            Monitor.PulseAll(_lock);
        }
    }

    public void OnCompleted()
    {
        lock (_lock)
        {
            _isCompleted = true;
            Monitor.PulseAll(_lock);
        }
    }

    public void OnError(Exception error)
    {
        lock (_lock)
        {
            _error = error;
            _isCompleted = true;
            Monitor.PulseAll(_lock);
        }
    }

    /// <summary>
    ///     Wait for a value from the index on which fulfills the condition, fail with the last value after the timeout
    /// </summary>
    public T WaitFor(Func<T, bool> condition, string what, int fromIndex = 0, TimeSpan? timeout = null)
    {
        var stopwatch = Stopwatch.StartNew();
        var limit = timeout ?? TimeSpan.FromSeconds(10);
        lock (_lock)
        {
            while (true)
            {
                for (var index = fromIndex; index < _values.Count; index++)
                {
                    if (condition(_values[index]))
                    {
                        return _values[index];
                    }
                }
                Assert.Null(_error);
                var remaining = limit - stopwatch.Elapsed;
                if (_isCompleted || remaining <= TimeSpan.Zero)
                {
                    var last = _values.Count > 0 ? _values[_values.Count - 1].ToString() : "none";
                    Assert.Fail($"No value {what} within {limit.TotalSeconds} s (completed: {_isCompleted}, values: {_values.Count}, last: {last})");
                }
                Monitor.Wait(_lock, remaining);
            }
        }
    }

    /// <summary>
    ///     Wait until the observable completed
    /// </summary>
    public bool WaitForCompleted(TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        lock (_lock)
        {
            while (!_isCompleted)
            {
                var remaining = timeout - stopwatch.Elapsed;
                if (remaining <= TimeSpan.Zero)
                {
                    return false;
                }
                Monitor.Wait(_lock, remaining);
            }
            return true;
        }
    }
}

public class UiAutomationTrackerTests
{
    private static readonly LogSource Log = new LogSource();
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public UiAutomationTrackerTests(ITestOutputHelper testOutputHelper)
    {
        LogSettings.RegisterDefaultLogger<XUnitLogger>(LogLevels.Verbose, testOutputHelper);
    }

    private static IEnumerable<UiAutomationArea> Flatten(UiAutomationArea area) => new[] { area }.Concat(area.Children.SelectMany(Flatten));

    /// <summary>
    ///     The same rectangle, give or take a pixel (WPF and UI Automation round differently)
    /// </summary>
    private static bool Near(NativeRect actual, NativeRect expected, int tolerance = 1) =>
        Math.Abs(actual.Left - expected.Left) <= tolerance && Math.Abs(actual.Top - expected.Top) <= tolerance
        && Math.Abs(actual.Right - expected.Right) <= tolerance && Math.Abs(actual.Bottom - expected.Bottom) <= tolerance;

    private static async Task<UiAutomationArea> FindTargetAreaAsync(TrackerTestWindow testWindow)
    {
        var root = await UiAutomationAreas.FindAreasAsync(testWindow.WindowHandle, maxDepth: 6, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(root);
        var area = Flatten(root).FirstOrDefault(candidate => candidate.Name == "Target");
        Assert.NotNull(area);
        return area;
    }

    private static void WaitUntil(Func<bool> condition, string what)
    {
        var stopwatch = Stopwatch.StartNew();
        while (!condition())
        {
            Assert.True(stopwatch.Elapsed < Timeout, $"Not {what} within {Timeout.TotalSeconds} s");
            Thread.Sleep(10);
        }
    }

    [Fact]
    public async Task FindAreas_HasRuntimeIds_WhichResolveToTheElement()
    {
        using var testWindow = new TrackerTestWindow();
        var area = await FindTargetAreaAsync(testWindow);
        var runtimeId = area.RuntimeId;
        Assert.NotNull(runtimeId);
        Assert.NotEmpty(runtimeId);
        // A copy: changing it doesn't change the area
        runtimeId[0]++;
        Assert.NotEqual(runtimeId[0], area.RuntimeId[0]);

        using var tracker = new UiAutomationTracker();
        var recorder = new Recorder<UiAutomationTrackedBounds>();
        using var subscription = tracker.Track(testWindow.WindowHandle, area).Subscribe(recorder);

        var first = recorder.WaitFor(_ => true, "at all");
        Assert.True(Near(first.Bounds, area.Bounds), $"{first} is not at {area.Bounds}");
        Assert.True(Near(first.Bounds, testWindow.TargetBounds), $"{first} is not at {testWindow.TargetBounds}");
        Assert.True(first.IsVisible);
        Assert.False(first.IsOffscreen);
    }

    [Fact]
    public void Track_ByPointWithoutRuntimeId_FindsTheElement()
    {
        using var testWindow = new TrackerTestWindow();
        var bounds = testWindow.TargetBounds;
        testWindow.SkipWhenNotVisibleAt(ScrollTestWindow.CenterOf(bounds));
        using var tracker = new UiAutomationTracker();
        var recorder = new Recorder<UiAutomationTrackedBounds>();
        using var subscription = tracker.Track(testWindow.WindowHandle, ScrollTestWindow.CenterOf(bounds), bounds).Subscribe(recorder);

        var first = recorder.WaitFor(_ => true, "at all");
        Assert.True(Near(first.Bounds, bounds), $"{first} is not at {bounds}");

        // Without runtime id, by point: an area built by hand
        var handMade = new UiAutomationArea(bounds, 50000, "Target");
        Assert.Null(handMade.RuntimeId);
        var handMadeRecorder = new Recorder<UiAutomationTrackedBounds>();
        using var handMadeSubscription = tracker.Track(testWindow.WindowHandle, handMade).Subscribe(handMadeRecorder);
        var handMadeFirst = handMadeRecorder.WaitFor(_ => true, "at all");
        Assert.True(Near(handMadeFirst.Bounds, bounds), $"{handMadeFirst} is not at {bounds}");
    }

    [Fact]
    public async Task Track_ScrollThePanel_TheBoundsFollow()
    {
        using var testWindow = new TrackerTestWindow();
        var area = await FindTargetAreaAsync(testWindow);
        using var tracker = new UiAutomationTracker();
        var recorder = new Recorder<UiAutomationTrackedBounds>();
        using var subscription = tracker.Track(testWindow.WindowHandle, area).Subscribe(recorder);
        recorder.WaitFor(_ => true, "at all");
        var count = recorder.Count;

        testWindow.ScrollTo(50);
        var expected = testWindow.TargetBounds;
        Assert.True(expected.Top < area.Bounds.Top, $"Scrolling didn't move the button: {expected}");

        var moved = recorder.WaitFor(value => Near(value.Bounds, expected), $"at {expected}", count);
        Assert.True(moved.IsVisible);
    }

    [Fact]
    public async Task Track_MoveTheWindow_TheBoundsFollow()
    {
        using var testWindow = new TrackerTestWindow();
        var area = await FindTargetAreaAsync(testWindow);
        using var tracker = new UiAutomationTracker();
        var recorder = new Recorder<UiAutomationTrackedBounds>();
        using var subscription = tracker.Track(testWindow.WindowHandle, area).Subscribe(recorder);
        recorder.WaitFor(_ => true, "at all");
        var count = recorder.Count;

        testWindow.MoveBy(40, 30);
        var expected = testWindow.TargetBounds;
        Assert.NotEqual(area.Bounds.Location, expected.Location);

        recorder.WaitFor(value => Near(value.Bounds, expected) && value.IsVisible, $"at {expected}", count);
    }

    [Fact]
    public async Task Track_ScrollOutOfView_IsNotVisible_AndBackAgain()
    {
        using var testWindow = new TrackerTestWindow();
        var area = await FindTargetAreaAsync(testWindow);
        using var tracker = new UiAutomationTracker();
        var recorder = new Recorder<UiAutomationTrackedBounds>();
        using var subscription = tracker.Track(testWindow.WindowHandle, area).Subscribe(recorder);
        recorder.WaitFor(value => value.IsVisible, "visible");
        var count = recorder.Count;

        testWindow.ScrollTo(600);
        var hidden = recorder.WaitFor(value => !value.IsVisible, "not visible", count);
        Assert.True(hidden.VisibleBounds.IsEmpty);
        count = recorder.Count;

        testWindow.ScrollTo(0);
        var expected = testWindow.TargetBounds;
        recorder.WaitFor(value => value.IsVisible && Near(value.Bounds, expected), $"visible at {expected}", count);
        Assert.False(recorder.IsCompleted);
    }

    [Fact]
    public async Task Track_RemoveTheElement_Completes()
    {
        using var testWindow = new TrackerTestWindow();
        var area = await FindTargetAreaAsync(testWindow);
        using var tracker = new UiAutomationTracker();
        var recorder = new Recorder<UiAutomationTrackedBounds>();
        using var subscription = tracker.Track(testWindow.WindowHandle, area).Subscribe(recorder);
        recorder.WaitFor(_ => true, "at all");

        testWindow.RemoveTarget();

        Assert.True(recorder.WaitForCompleted(Timeout), "The observable didn't complete after the element was removed");
        WaitUntil(() => tracker.TrackedCount == 0, "untracked");
    }

    [Fact]
    public async Task Track_CloseTheWindow_Completes()
    {
        var testWindow = new TrackerTestWindow();
        var area = await FindTargetAreaAsync(testWindow);
        using var tracker = new UiAutomationTracker();
        var recorder = new Recorder<UiAutomationTrackedBounds>();
        using var subscription = tracker.Track(testWindow.WindowHandle, area).Subscribe(recorder);
        recorder.WaitFor(_ => true, "at all");

        testWindow.Dispose();

        Assert.True(recorder.WaitForCompleted(Timeout), "The observable didn't complete after the window closed");
    }

    [Fact]
    public async Task Dispose_NoValuesAfterwards()
    {
        using var testWindow = new TrackerTestWindow();
        var area = await FindTargetAreaAsync(testWindow);
        var tracker = new UiAutomationTracker();
        var disposedRecorder = new Recorder<UiAutomationTrackedBounds>();
        var subscription = tracker.Track(testWindow.WindowHandle, area).Subscribe(disposedRecorder);
        var keptRecorder = new Recorder<UiAutomationTrackedBounds>();
        tracker.Track(testWindow.WindowHandle, area).Subscribe(keptRecorder);
        disposedRecorder.WaitFor(_ => true, "at all");
        keptRecorder.WaitFor(_ => true, "at all");
        Assert.Equal(2, tracker.TrackedCount);

        // Disposing the subscription removes its handlers on the tracker's thread
        subscription.Dispose();
        WaitUntil(() => tracker.TrackedCount == 1, "one left");
        var countAfterDispose = disposedRecorder.Count;
        var keptCount = keptRecorder.Count;
        testWindow.ScrollTo(40);
        var expected = testWindow.TargetBounds;
        keptRecorder.WaitFor(value => Near(value.Bounds, expected), $"at {expected}", keptCount);
        Assert.Equal(countAfterDispose, disposedRecorder.Count);
        Assert.False(disposedRecorder.IsCompleted);

        // Disposing the tracker completes the rest and removes everything
        tracker.Dispose();
        Assert.True(keptRecorder.IsCompleted);
        Assert.Equal(0, tracker.TrackedCount);
        keptCount = keptRecorder.Count;
        testWindow.ScrollTo(0);
        testWindow.MoveBy(20, 20);
        Thread.Sleep(300);
        Assert.Equal(keptCount, keptRecorder.Count);
        Assert.Equal(countAfterDispose, disposedRecorder.Count);

        // A disposed tracker refuses new subscriptions
        var lateRecorder = new Recorder<UiAutomationTrackedBounds>();
        tracker.Track(testWindow.WindowHandle, area).Subscribe(lateRecorder);
        Assert.True(lateRecorder.IsCompleted);
    }

    [Fact]
    public void Track_NoElementThere_Completes()
    {
        using var testWindow = new TrackerTestWindow();
        using var tracker = new UiAutomationTracker();
        var recorder = new Recorder<UiAutomationTrackedBounds>();
        // Bounds nothing in the window has, and a runtime id nobody has
        var nowhere = new UiAutomationArea(new NativeRect(1, 1, 3, 3), 50000, "Nowhere", null, new[] { 42, 4711, 815 });
        using var subscription = tracker.Track(testWindow.WindowHandle, nowhere).Subscribe(recorder);

        Assert.True(recorder.WaitForCompleted(Timeout));
        Assert.Equal(0, recorder.Count);
    }

    [Fact]
    public async Task TrackText_ScrollThePanel_TheRectanglesFollow()
    {
        using var testWindow = new TrackerTestWindow();
        var textBoxBounds = testWindow.TextBoxBounds;
        var snapshot = await UiAutomationText.ReadVisibleTextAsync(testWindow.WindowHandle, textBoxBounds, cancellationToken: TestContext.Current.CancellationToken);
        var word = snapshot.Words.FirstOrDefault(candidate => candidate.Text.Trim() == "words");
        Assert.NotNull(word);
        testWindow.SkipWhenNotVisibleAt(ScrollTestWindow.CenterOf(word.Bounds));

        using var tracker = new UiAutomationTracker();
        var recorder = new Recorder<UiAutomationTrackedText>();
        using var subscription = tracker.TrackText(testWindow.WindowHandle, word).Subscribe(recorder);
        var first = recorder.WaitFor(_ => true, "at all");
        Log.Info().WriteLine("Tracked {0}: {1}", word, first);
        Assert.Equal("words", first.Text.Trim());
        Assert.NotEmpty(first.Rectangles);
        Assert.True(first.IsVisible);
        Assert.True(first.Bounds.IntersectsWith(word.Bounds), $"{first} is not at {word.Bounds}");
        var count = recorder.Count;

        var before = testWindow.TargetBounds;
        testWindow.ScrollTo(30);
        var shift = testWindow.TargetBounds.Top - before.Top;
        Assert.True(shift < 0);

        recorder.WaitFor(value => value.Rectangles.Count > 0 && Math.Abs(value.Bounds.Top - (first.Bounds.Top + shift)) <= 1, $"shifted by {shift}", count);

        testWindow.ScrollTo(800);
        recorder.WaitFor(value => !value.IsVisible, "not visible", count);
    }

    /// <summary>
    ///     What the runtime id costs in FindAreasAsync: a window with many visible elements, read with and without it, alternating
    /// </summary>
    [Fact]
    public async Task FindAreas_RuntimeIdCost_IsSmall()
    {
        using var testWindow = new ManyButtonsTestWindow(1500);
        var (with, without, count) = await MeasureAsync(testWindow.WindowHandle, 6, 7);
        Log.Info().WriteLine("FindAreasAsync on {0} areas: {1:F1} ms with runtime ids, {2:F1} ms without ({3:+0.0;-0.0}%)", count, with, without, (with - without) * 100 / without);
    }

    /// <summary>
    ///     The same measurement on the windows of browsers and Explorer which are open (on a developer machine), skipped when there are none
    /// </summary>
    [Fact]
    public async Task FindAreas_RuntimeIdCost_OnOpenApplications()
    {
        var windows = new List<(string Name, IntPtr Handle)>();
        foreach (var name in new[] { "msedge", "chrome", "firefox", "explorer" })
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                if (process.MainWindowHandle != IntPtr.Zero && !string.IsNullOrEmpty(process.MainWindowTitle) && !User32.User32Api.IsIconic(process.MainWindowHandle))
                {
                    windows.Add(($"{name}: {process.MainWindowTitle}", process.MainWindowHandle));
                }
            }
        }
        Assert.SkipWhen(windows.Count == 0, "No browser or Explorer window is open");
        foreach (var (name, handle) in windows)
        {
            var (with, without, count) = await MeasureAsync(handle, 12, 5);
            Log.Info().WriteLine("FindAreasAsync on {0} ({1} areas): {2:F1} ms with runtime ids, {3:F1} ms without", name, count, with, without);
        }
    }

    /// <summary>
    ///     TEMPORARY, only on the CI runner: Edge with a long page and Explorer with a folder of many files, measured like
    ///     <see cref="FindAreas_RuntimeIdCost_OnOpenApplications"/>
    /// </summary>
    [Fact]
    public async Task FindAreas_RuntimeIdCost_EdgeAndExplorer_OnCi()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Only on the CI runner, it starts Edge and Explorer");
        var marker = "DapploRuntimeIdCost" + Guid.NewGuid().ToString("N").Substring(0, 8);
        var directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), marker);
        System.IO.Directory.CreateDirectory(directory);
        var html = new System.Text.StringBuilder($"<html><head><title>{marker}</title></head><body><h1>Runtime id cost</h1>");
        for (var index = 0; index < 300; index++)
        {
            html.Append($"<p>Paragraph {index} with <a href=\"https://example.com/{index}\">a link</a> and some <b>bold</b> text, <button>Button {index}</button></p>");
        }
        html.Append("<table>");
        for (var row = 0; row < 200; row++)
        {
            html.Append($"<tr><td>Row {row}</td><td>Cell</td><td><input value=\"{row}\"></td></tr>");
        }
        html.Append("</table></body></html>");
        var page = System.IO.Path.Combine(directory, "page.html");
        System.IO.File.WriteAllText(page, html.ToString());
        var files = System.IO.Path.Combine(directory, "files");
        System.IO.Directory.CreateDirectory(files);
        for (var index = 0; index < 2000; index++)
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(files, $"file{index:0000}.txt"), "x");
        }

        var results = new List<string>();
        using (var manyButtons = new ManyButtonsTestWindow(1500))
        {
            var (with, without, count) = await MeasureAsync(manyButtons.WindowHandle, 6, 7);
            results.Add($"WPF {count} areas: {with:F1} ms with, {without:F1} ms without");
        }
        var edgePath = new[] { @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", @"C:\Program Files\Microsoft\Edge\Application\msedge.exe" }
            .FirstOrDefault(System.IO.File.Exists);
        Process edge = null;
        try
        {
            if (edgePath is not null)
            {
                edge = Process.Start(edgePath, $"--user-data-dir=\"{System.IO.Path.Combine(directory, "profile")}\" --no-first-run --no-default-browser-check --start-maximized --new-window \"{page}\"");
                var edgeWindow = WaitForWindow(handle => User32.User32Api.GetText(handle)?.Contains(marker) == true);
                if (edgeWindow != IntPtr.Zero)
                {
                    // Let the accessibility tree be built
                    await UiAutomationAreas.FindAreasAsync(edgeWindow, 12, cancellationToken: TestContext.Current.CancellationToken);
                    foreach (var depth in new[] { 5, 12 })
                    {
                        var (with, without, count) = await MeasureAsync(edgeWindow, depth, 7);
                        results.Add($"Edge maxDepth {depth}, {count} areas: {with:F1} ms with, {without:F1} ms without");
                    }
                }
                else
                {
                    results.Add("Edge window not found");
                }
            }
            Process.Start("explorer.exe", $"\"{files}\"");
            var explorerWindow = WaitForWindow(handle => User32.User32Api.GetClassname(handle) == "CabinetWClass" && User32.User32Api.GetText(handle)?.Contains("files") == true);
            if (explorerWindow != IntPtr.Zero)
            {
                User32.User32Api.ShowWindow(explorerWindow, User32.Enums.ShowWindowCommands.Maximize);
                await UiAutomationAreas.FindAreasAsync(explorerWindow, 12, cancellationToken: TestContext.Current.CancellationToken);
                foreach (var depth in new[] { 5, 12 })
                {
                    var (with, without, count) = await MeasureAsync(explorerWindow, depth, 7);
                    results.Add($"Explorer maxDepth {depth}, {count} areas: {with:F1} ms with, {without:F1} ms without");
                }
                User32.User32Api.PostMessage(explorerWindow, Messages.Enums.WindowsMessages.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            }
            else
            {
                results.Add("Explorer window not found");
            }
        }
        finally
        {
            try
            {
                edge?.Kill();
            }
            catch (Exception)
            {
                // gone already
            }
        }
        // TEMPORARY: the numbers as the failure message, so they are visible in the annotations of the CI run
        Assert.Fail("RUNTIMEID " + string.Join(" | ", results));
    }

    private static IntPtr WaitForWindow(Func<IntPtr, bool> predicate)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < TimeSpan.FromSeconds(30))
        {
            var window = Desktop.WindowsEnumerator.EnumerateWindows(null, candidate => predicate(candidate.Handle)).FirstOrDefault();
            if (window is not null)
            {
                return window.Handle;
            }
            Thread.Sleep(250);
        }
        return IntPtr.Zero;
    }

    private static readonly PropertyInfo IncludeRuntimeId = typeof(UiAutomationAreas).GetProperty("IncludeRuntimeId", BindingFlags.NonPublic | BindingFlags.Static);

    /// <summary>
    ///     The median duration of FindAreasAsync with and without runtime ids, alternating, after one read to warm up
    /// </summary>
    private static async Task<(double With, double Without, int Count)> MeasureAsync(IntPtr windowHandle, int maxDepth, int rounds)
    {
        Assert.NotNull(IncludeRuntimeId);
        var with = new List<double>();
        var without = new List<double>();
        var count = 0;
        try
        {
            var warmUp = await UiAutomationAreas.FindAreasAsync(windowHandle, maxDepth, contentWait: TimeSpan.Zero, cancellationToken: TestContext.Current.CancellationToken);
            count = warmUp is null ? 0 : Flatten(warmUp).Count();
            for (var round = 0; round < rounds; round++)
            {
                foreach (var include in round % 2 == 0 ? new[] { true, false } : new[] { false, true })
                {
                    IncludeRuntimeId.SetValue(null, include);
                    var stopwatch = Stopwatch.StartNew();
                    await UiAutomationAreas.FindAreasAsync(windowHandle, maxDepth, contentWait: TimeSpan.Zero, cancellationToken: TestContext.Current.CancellationToken);
                    (include ? with : without).Add(stopwatch.Elapsed.TotalMilliseconds);
                }
            }
        }
        finally
        {
            IncludeRuntimeId.SetValue(null, true);
        }
        static double Median(List<double> values)
        {
            values.Sort();
            return values[values.Count / 2];
        }
        return (Median(with), Median(without), count);
    }
}

/// <summary>
///     A WPF window full of small buttons, a large tree of visible elements
/// </summary>
internal sealed class ManyButtonsTestWindow : ScrollTestWindow
{
    private readonly int _count;
    private WpfWindows.Window _window;
    private Dispatcher _dispatcher;

    public ManyButtonsTestWindow(int count) : base(nameof(ManyButtonsTestWindow), start: false)
    {
        _count = count;
        Start();
    }

    protected override void Run()
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        var panel = new WrapPanel();
        for (var index = 0; index < _count; index++)
        {
            panel.Children.Add(new Button { Content = index.ToString(), Width = 24, Height = 18, Padding = new WpfWindows.Thickness(0), FontSize = 8 });
        }
        _window = new WpfWindows.Window
        {
            Title = "Dapplo.Windows UI Automation many buttons",
            Left = 100,
            Top = 100,
            Width = 1000,
            Height = 700,
            Topmost = true,
            ShowInTaskbar = false,
            Content = panel
        };
        _window.Loaded += (_, _) => _dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
        {
            WindowHandle = new WpfWindows.Interop.WindowInteropHelper(_window).Handle;
            ScrollingHandle = WindowHandle;
            SignalReady();
        }));
        _window.Closed += (_, _) => _dispatcher.InvokeShutdown();
        _window.Show();
        Dispatcher.Run();
    }

    public override NativeRect ScrollingBounds => NativeRect.Empty;

    public override T Invoke<T>(Func<T> func) => _dispatcher.Invoke(func);

    public override void Close() => _dispatcher.Invoke(_window.Close);
}
