using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace FuzzyMatcher;

/// <summary>
/// Alternative data layout: all commands stored in a single contiguous string
/// with a parallel offset/length array. No individual string objects.
///
/// Memory layout:
///   char[]  _blob     — one contiguous buffer: "storage\0storage account\0..."
///   Entry[] _entries  — offset + length + token metadata per command
///
/// In a source-generated build, _blob would be a const string (PE metadata,
/// zero heap allocation) and _entries would be ReadOnlySpan&lt;byte&gt; (also PE).
/// </summary>
public static class CommandDataContiguous
{
    private static readonly string _blob;
    private static readonly ContiguousEntry[] _entries;
    private static readonly int _commandCount;

    static CommandDataContiguous()
    {
        var lines = CommandData.LoadLines();
        _commandCount = lines.Length;

        // Build contiguous blob: all commands concatenated with null separators
        var totalChars = 0;
        for (int i = 0; i < lines.Length; i++)
            totalChars += lines[i].Length + 1; // +1 for separator

        var chars = new char[totalChars];
        _entries = new ContiguousEntry[lines.Length];
        int offset = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            var lower = lines[i].ToLowerInvariant();
            lower.AsSpan().CopyTo(chars.AsSpan(offset));
            chars[offset + lower.Length] = '\0';

            _entries[i] = BuildEntry(lower, offset);
            offset += lower.Length + 1;
        }

        _blob = new string(chars);
    }

    public static int CommandCount
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _commandCount;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ReadOnlySpan<char> GetCommand(int index)
    {
        ref readonly var e = ref _entries[index];
        return _blob.AsSpan(e.Offset, e.Length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetCommandString(int index)
    {
        ref readonly var e = ref _entries[index];
        return _blob.Substring(e.Offset, e.Length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ref readonly ContiguousEntry GetEntry(int index) => ref _entries[index];

    private static ContiguousEntry BuildEntry(string command, int blobOffset)
    {
        Span<byte> starts = stackalloc byte[ContiguousEntry.MaxTokens];
        int tokenCount = 0;
        starts[0] = 0;
        tokenCount = 1;

        for (int i = 1; i < command.Length && tokenCount < ContiguousEntry.MaxTokens; i++)
        {
            if (command[i] == ' ')
                starts[tokenCount++] = (byte)(i + 1);
        }

        return new ContiguousEntry((ushort)blobOffset, (byte)command.Length, (byte)tokenCount, starts);
    }

    /// <summary>
    /// 12 bytes per command: blob offset (2) + length (1) + token count (1) + packed token starts (8).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct ContiguousEntry
    {
        public const int MaxTokens = 8;

        public readonly ushort Offset;     // offset into the blob string
        public readonly byte Length;        // command string length
        public readonly byte TokenCount;
        private readonly ulong _tokenStarts;

        public ContiguousEntry(ushort offset, byte length, byte tokenCount, ReadOnlySpan<byte> starts)
        {
            Offset = offset;
            Length = length;
            TokenCount = tokenCount;
            ulong packed = 0;
            for (int i = 0; i < tokenCount && i < MaxTokens; i++)
                packed |= (ulong)starts[i] << (i * 8);
            _tokenStarts = packed;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetTokenStart(int index) => (byte)(_tokenStarts >> (index * 8));
    }
}
