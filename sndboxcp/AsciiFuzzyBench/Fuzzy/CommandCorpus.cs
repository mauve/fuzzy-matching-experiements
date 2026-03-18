using System.Text;

namespace AsciiFuzzyBench.Fuzzy;

internal static partial class CommandCorpus
{
    public static ReadOnlySpan<byte> GetCommandBytes(int commandId)
    {
        var offset = CommandOffsets[commandId];
        var length = CommandLengths[commandId];
        return Blob.AsSpan(offset, length);
    }

    public static string GetCommandString(int commandId)
    {
        return Encoding.ASCII.GetString(GetCommandBytes(commandId));
    }
}
