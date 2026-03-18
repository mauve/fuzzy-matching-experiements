using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace FuzzyMatcher;

/// <summary>
/// Static command data. In production this would be source-generated with
/// all strings pre-lowercased and token boundaries precomputed as static readonly arrays.
/// For this demo, we load from an embedded resource once at init time.
/// </summary>
public static class CommandData
{
    private static readonly string[] s_commands;
    private static readonly CommandEntry[] s_entries;

    static CommandData()
    {
        var lines = LoadCommandLines();
        s_commands = new string[lines.Length];
        s_entries = new CommandEntry[lines.Length];

        for (int i = 0; i < lines.Length; i++)
        {
            // Pre-lowercase (in production, source generator does this at compile time)
            s_commands[i] = lines[i].ToLowerInvariant();
            s_entries[i] = BuildEntry(s_commands[i]);
        }
    }

    internal static string[] LoadLines() => LoadCommandLines();

    private static string[] LoadCommandLines()
    {
        // Try embedded resource first, fall back to file
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("commands.txt", StringComparison.Ordinal));

        string text;
        if (resourceName != null)
        {
            using var stream = assembly.GetManifestResourceStream(resourceName)!;
            using var reader = new StreamReader(stream);
            text = reader.ReadToEnd();
        }
        else
        {
            // Fallback: look for file next to assembly
            var dir = Path.GetDirectoryName(assembly.Location) ?? ".";
            var path = Path.Combine(dir, "commands.txt");
            if (!File.Exists(path))
            {
                // Try project directory
                path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "src", "FuzzyMatcher", "commands.txt");
            }
            text = File.ReadAllText(path);
        }

        return text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public static int CommandCount
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => s_commands.Length;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ReadOnlySpan<char> GetCommand(int index) => s_commands[index];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetCommandString(int index) => s_commands[index];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ref readonly CommandEntry GetEntry(int index) => ref s_entries[index];

    private static CommandEntry BuildEntry(string command)
    {
        Span<byte> starts = stackalloc byte[CommandEntry.MaxTokens];
        int tokenCount = 0;
        starts[0] = 0;
        tokenCount = 1;

        for (int i = 1; i < command.Length && tokenCount < CommandEntry.MaxTokens; i++)
        {
            if (command[i] == ' ')
            {
                starts[tokenCount++] = (byte)(i + 1);
            }
        }

        return new CommandEntry((byte)tokenCount, starts);
    }

    [StructLayout(LayoutKind.Sequential)]
    public readonly struct CommandEntry
    {
        public const int MaxTokens = 8;

        public readonly byte TokenCount;
        private readonly ulong _tokenStarts;

        public CommandEntry(byte tokenCount, ReadOnlySpan<byte> starts)
        {
            TokenCount = tokenCount;
            ulong packed = 0;
            for (int i = 0; i < tokenCount && i < MaxTokens; i++)
            {
                packed |= (ulong)starts[i] << (i * 8);
            }
            _tokenStarts = packed;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetTokenStart(int index) => (byte)(_tokenStarts >> (index * 8));
    }
}
