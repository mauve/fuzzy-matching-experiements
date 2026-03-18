using FuzzyMatcher;
using Xunit.Abstractions;

namespace FuzzyMatcher.Tests;

public class MemoryComparison
{
    private readonly ITestOutputHelper _out;
    public MemoryComparison(ITestOutputHelper output) => _out = output;

    [Fact]
    public void CompareMemoryLayouts()
    {
        // Force both to initialize
        _ = CommandData.CommandCount;
        _ = CommandDataContiguous.CommandCount;

        _out.WriteLine($"Command count: {CommandData.CommandCount}");
        _out.WriteLine("");

        // Estimate string[] layout memory
        int totalStringChars = 0;
        int minLen = int.MaxValue, maxLen = 0;
        for (int i = 0; i < CommandData.CommandCount; i++)
        {
            int len = CommandData.GetCommandString(i).Length;
            totalStringChars += len;
            minLen = Math.Min(minLen, len);
            maxLen = Math.Max(maxLen, len);
        }

        int count = CommandData.CommandCount;
        // .NET string object: 16 bytes header + 4 bytes length + chars * 2 + 2 (null term), rounded to 8
        long stringArrayOverhead = count * 8L; // array of references
        long stringObjectsBytes = 0;
        for (int i = 0; i < count; i++)
        {
            int len = CommandData.GetCommandString(i).Length;
            // Object header (16) + length (4) + chars (len*2) + null (2), rounded up to 8
            long objSize = 16 + 4 + (len * 2) + 2;
            objSize = (objSize + 7) & ~7L; // align to 8
            stringObjectsBytes += objSize;
        }
        long entryArrayBytes = count * 9L + 16; // 9 bytes per entry + array header
        long totalStringArrayLayout = stringArrayOverhead + 16 + stringObjectsBytes + entryArrayBytes;

        _out.WriteLine("=== Layout A: string[] (current) ===");
        _out.WriteLine($"  string[] reference array:  {count} x 8 = {count * 8:N0} bytes");
        _out.WriteLine($"  {count} string objects:     {stringObjectsBytes:N0} bytes");
        _out.WriteLine($"    (each: 16 header + 4 len + chars*2 + 2 null, aligned to 8)");
        _out.WriteLine($"  CommandEntry[] array:      {count} x 9 = {count * 9:N0} bytes");
        _out.WriteLine($"  Total heap:                {totalStringArrayLayout:N0} bytes ({totalStringArrayLayout / 1024:N0} KB)");
        _out.WriteLine($"  GC tracked objects:        {count + 2} (1 string array + {count} strings + 1 entry array)");
        _out.WriteLine("");

        // Estimate contiguous layout memory
        int blobChars = totalStringChars + count; // chars + null separators
        long blobBytes = 16 + 4 + (blobChars * 2) + 2; // one big string object
        blobBytes = (blobBytes + 7) & ~7L;
        long contiguousEntryBytes = count * 12L + 16; // 12 bytes per ContiguousEntry + array header
        long totalContiguousLayout = blobBytes + contiguousEntryBytes;

        _out.WriteLine("=== Layout B: contiguous string (alternative) ===");
        _out.WriteLine($"  Single blob string:        {blobChars:N0} chars = {blobBytes:N0} bytes");
        _out.WriteLine($"  ContiguousEntry[] array:   {count} x 12 = {count * 12:N0} bytes");
        _out.WriteLine($"  Total heap:                {totalContiguousLayout:N0} bytes ({totalContiguousLayout / 1024:N0} KB)");
        _out.WriteLine($"  GC tracked objects:        2 (1 string + 1 entry array)");
        _out.WriteLine("");

        _out.WriteLine("=== Comparison ===");
        _out.WriteLine($"  Heap savings:    {totalStringArrayLayout - totalContiguousLayout:N0} bytes ({(totalStringArrayLayout - totalContiguousLayout) / 1024:N0} KB)");
        _out.WriteLine($"  Ratio:           {(double)totalContiguousLayout / totalStringArrayLayout:P1} of string[] layout");
        _out.WriteLine($"  GC objects saved: {count} (eliminates {count} individual string objects)");
        _out.WriteLine("");

        _out.WriteLine("=== Layout C: source-generated (theoretical) ===");
        _out.WriteLine($"  const string in PE .text:  {blobChars:N0} chars — 0 bytes heap");
        _out.WriteLine($"  ReadOnlySpan<byte> metadata in PE .text: {count * 12:N0} bytes — 0 bytes heap");
        _out.WriteLine($"  Total heap:                0 bytes");
        _out.WriteLine($"  GC tracked objects:        0");
        _out.WriteLine("");

        _out.WriteLine("=== String stats ===");
        _out.WriteLine($"  Total chars:  {totalStringChars:N0}");
        _out.WriteLine($"  Min length:   {minLen}");
        _out.WriteLine($"  Max length:   {maxLen}");
        _out.WriteLine($"  Avg length:   {(double)totalStringChars / count:F1}");
    }
}
