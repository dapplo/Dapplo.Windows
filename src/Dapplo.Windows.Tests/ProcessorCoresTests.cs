// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using Dapplo.Windows.Kernel32;
using Dapplo.Windows.Kernel32.Enums;
using Xunit;

namespace Dapplo.Windows.Tests;

public class ProcessorCoresTests
{
    private readonly ITestOutputHelper _testOutputHelper;

    public ProcessorCoresTests(ITestOutputHelper testOutputHelper)
    {
        _testOutputHelper = testOutputHelper;
    }

    /// <summary>
    ///     Build a SYSTEM_LOGICAL_PROCESSOR_INFORMATION_EX record with a PROCESSOR_RELATIONSHIP, in the layout of the current process
    /// </summary>
    private static byte[] CoreRecord(byte efficiencyClass, ulong mask, ushort group = 0, LogicalProcessorRelationship relationship = LogicalProcessorRelationship.ProcessorCore)
    {
        int pointerSize = IntPtr.Size;
        int groupAffinitySize = pointerSize + 8;
        var record = new byte[8 + 24 + groupAffinitySize];
        BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0), (int)relationship);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4), (uint)record.Length);
        bool smt = (mask & (mask - 1)) != 0;
        record[8] = (byte)(smt ? ProcessorRelationshipFlags.Smt : ProcessorRelationshipFlags.None);
        record[9] = efficiencyClass;
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8 + 22), 1);
        if (pointerSize == 8)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(record.AsSpan(32), mask);
        }
        else
        {
            BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(32), (uint)mask);
        }
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(32 + pointerSize), group);
        return record;
    }

    private static byte[] Concat(params byte[][] records)
    {
        var result = new List<byte>();
        foreach (var record in records)
        {
            result.AddRange(record);
        }
        return result.ToArray();
    }

    [Fact]
    public void FromBuffer_Hybrid()
    {
        var buffer = Concat(
            CoreRecord(1, 0b11),
            CoreRecord(1, 0b1100),
            // A record of another relationship is skipped
            CoreRecord(0, 0xFF, relationship: LogicalProcessorRelationship.Cache),
            CoreRecord(0, 1 << 4),
            CoreRecord(0, 1 << 5));

        var topology = ProcessorTopology.FromBuffer(buffer);

        Assert.Equal(4, topology.PhysicalCoreCount);
        Assert.Equal(6, topology.LogicalProcessorCount);
        Assert.True(topology.IsHybrid);
        Assert.Equal(1, topology.HighestEfficiencyClass);
        Assert.Equal(2, topology.PerformanceCoreCount);
        Assert.Equal(4, topology.PerformanceLogicalProcessorCount);

        var performanceCore = topology.Cores[1];
        Assert.Equal(1, performanceCore.EfficiencyClass);
        Assert.Equal(2, performanceCore.LogicalProcessorCount);
        Assert.True(performanceCore.IsSmt);
        Assert.Equal(0b1100UL, performanceCore.AffinityMask);
        Assert.Equal(0, performanceCore.Group);

        var efficiencyCore = topology.Cores[3];
        Assert.Equal(0, efficiencyCore.EfficiencyClass);
        Assert.Equal(1, efficiencyCore.LogicalProcessorCount);
        Assert.False(efficiencyCore.IsSmt);
    }

    [Fact]
    public void FromBuffer_NonHybrid()
    {
        var buffer = Concat(
            CoreRecord(0, 0b11),
            CoreRecord(0, 0b1100),
            CoreRecord(0, 0b110000),
            CoreRecord(0, 0b11000000, group: 1));

        var topology = ProcessorTopology.FromBuffer(buffer);

        Assert.Equal(4, topology.PhysicalCoreCount);
        Assert.Equal(8, topology.LogicalProcessorCount);
        Assert.False(topology.IsHybrid);
        Assert.Equal(4, topology.PerformanceCoreCount);
        Assert.Equal(8, topology.PerformanceLogicalProcessorCount);
        Assert.Equal(1, topology.Cores[3].Group);
    }

    [Fact]
    public void FromBuffer_EmptyOrMalformed()
    {
        Assert.Same(ProcessorTopology.Empty, ProcessorTopology.FromBuffer(ReadOnlySpan<byte>.Empty));
        Assert.Equal(0, ProcessorTopology.Empty.PhysicalCoreCount);
        Assert.Equal(0, ProcessorTopology.Empty.PerformanceCoreCount);
        Assert.False(ProcessorTopology.Empty.IsHybrid);

        // The second record claims more bytes than there are, the walk stops after the first
        var second = CoreRecord(0, 0b11);
        BinaryPrimitives.WriteUInt32LittleEndian(second.AsSpan(4), 1000);
        var topology = ProcessorTopology.FromBuffer(Concat(CoreRecord(0, 0b11), second));
        Assert.Equal(1, topology.PhysicalCoreCount);

        // A size of 0 would loop forever
        var zeroSize = CoreRecord(0, 0b11);
        BinaryPrimitives.WriteUInt32LittleEndian(zeroSize.AsSpan(4), 0);
        Assert.Equal(0, ProcessorTopology.FromBuffer(zeroSize).PhysicalCoreCount);
    }

    [Fact]
    public void ProcessorCores_Live()
    {
        var cores = ProcessorCores.GetCores();
        foreach (var core in cores)
        {
            _testOutputHelper.WriteLine(core.ToString());
        }
        _testOutputHelper.WriteLine($"Physical cores {ProcessorCores.PhysicalCoreCount}, hybrid {ProcessorCores.IsHybrid}, performance cores {ProcessorCores.PerformanceCoreCount}");

        Assert.True(ProcessorCores.PhysicalCoreCount > 0);
        Assert.True(ProcessorCores.PerformanceCoreCount > 0);
        Assert.True(ProcessorCores.PerformanceCoreCount <= ProcessorCores.PhysicalCoreCount);
        Assert.Equal(ProcessorCores.PhysicalCoreCount, cores.Count);
        Assert.True(ProcessorCores.Topology.LogicalProcessorCount >= ProcessorCores.PhysicalCoreCount);
        // Cached
        Assert.Same(ProcessorCores.Topology, ProcessorCores.Topology);
    }
}
