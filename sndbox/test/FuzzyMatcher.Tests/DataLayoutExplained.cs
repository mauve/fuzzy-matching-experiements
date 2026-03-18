using FuzzyMatcher;
using Xunit.Abstractions;

namespace FuzzyMatcher.Tests;

public class DataLayoutExplained
{
    private readonly ITestOutputHelper _out;
    public DataLayoutExplained(ITestOutputHelper output) => _out = output;

    [Fact]
    public void ShowDataLayout()
    {
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("PRECOMPUTED STATIC DATA LAYOUT");
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("");
        _out.WriteLine("Two parallel arrays, initialized once at startup:");
        _out.WriteLine("");
        _out.WriteLine("  string[]       s_commands  — pre-lowercased command strings");
        _out.WriteLine("  CommandEntry[] s_entries   — packed token metadata per command");
        _out.WriteLine("");
        _out.WriteLine($"Total commands: {CommandData.CommandCount}");
        _out.WriteLine($"Memory: {CommandData.CommandCount} × string + {CommandData.CommandCount} × 9 bytes (CommandEntry)");
        _out.WriteLine("");

        _out.WriteLine("───────────────────────────────────────────────────────────────");
        _out.WriteLine("ARRAY 1: s_commands[] — the command strings");
        _out.WriteLine("───────────────────────────────────────────────────────────────");
        _out.WriteLine("");
        _out.WriteLine("Each entry is a pre-lowercased string. At query time, the matcher");
        _out.WriteLine("reads them as ReadOnlySpan<char> (no copy, no allocation).");
        _out.WriteLine("");
        _out.WriteLine("Examples:");
        for (int i = 0; i < Math.Min(8, CommandData.CommandCount); i++)
        {
            _out.WriteLine($"  [{i,4}] \"{CommandData.GetCommandString(i)}\"");
        }
        _out.WriteLine("  ...");

        // Find a long one and a short one
        int longestIdx = 0, shortestIdx = 0;
        for (int i = 0; i < CommandData.CommandCount; i++)
        {
            if (CommandData.GetCommandString(i).Length > CommandData.GetCommandString(longestIdx).Length)
                longestIdx = i;
            if (CommandData.GetCommandString(i).Length < CommandData.GetCommandString(shortestIdx).Length)
                shortestIdx = i;
        }
        _out.WriteLine($"  [{shortestIdx,4}] \"{CommandData.GetCommandString(shortestIdx)}\"  (shortest: {CommandData.GetCommandString(shortestIdx).Length} chars)");
        _out.WriteLine($"  [{longestIdx,4}] \"{CommandData.GetCommandString(longestIdx)}\"  (longest: {CommandData.GetCommandString(longestIdx).Length} chars)");
        _out.WriteLine("");
        _out.WriteLine("In a source-generated build, these would be a single const string");
        _out.WriteLine("with null separators (lives in PE metadata, zero heap allocation):");
        _out.WriteLine("  const string Raw = \"storage\\0storage account\\0storage account create\\0...\";");
        _out.WriteLine("  static ReadOnlySpan<char> Commands => Raw;  // no copy");
        _out.WriteLine("");

        _out.WriteLine("───────────────────────────────────────────────────────────────");
        _out.WriteLine("ARRAY 2: s_entries[] — packed token metadata (CommandEntry)");
        _out.WriteLine("───────────────────────────────────────────────────────────────");
        _out.WriteLine("");
        _out.WriteLine("Each CommandEntry is 9 bytes (1 byte TokenCount + 8 bytes packed offsets):");
        _out.WriteLine("");
        _out.WriteLine("  struct CommandEntry {");
        _out.WriteLine("      byte  TokenCount;    // number of space-delimited tokens (1-8)");
        _out.WriteLine("      ulong _tokenStarts;  // 8 packed byte offsets into the command string");
        _out.WriteLine("  }");
        _out.WriteLine("");
        _out.WriteLine("The _tokenStarts field packs up to 8 token start positions into a single");
        _out.WriteLine("ulong (64 bits). Each token start is a byte (0-255), and they're packed");
        _out.WriteLine("at bit offsets 0, 8, 16, 24, 32, 40, 48, 56:");
        _out.WriteLine("");
        _out.WriteLine("  _tokenStarts = offset[0] | (offset[1] << 8) | (offset[2] << 16) | ...");
        _out.WriteLine("");
        _out.WriteLine("Extracting token i's start offset is a single shift + mask:");
        _out.WriteLine("  GetTokenStart(i) => (byte)(_tokenStarts >> (i * 8))");
        _out.WriteLine("");

        _out.WriteLine("Examples of how commands map to entries:");
        _out.WriteLine("");

        ShowEntry("storage account create");
        ShowEntry("keyvault certificate deleted recover");
        ShowEntry("network virtualnetworkgateway show");
        ShowEntry("webpubsubdata grant-permission grant");
        ShowEntry("compute virtualmachinescalesetvm run-command");

        _out.WriteLine("───────────────────────────────────────────────────────────────");
        _out.WriteLine("HOW THE MATCHER USES THIS DATA");
        _out.WriteLine("───────────────────────────────────────────────────────────────");
        _out.WriteLine("");
        _out.WriteLine("During matching, the matcher needs to iterate candidate tokens.");
        _out.WriteLine("Without precomputed entries, it would need to scan for spaces");
        _out.WriteLine("on every candidate × every query. With entries:");
        _out.WriteLine("");
        _out.WriteLine("  var candidate = s_commands[i];       // ReadOnlySpan<char>, no alloc");
        _out.WriteLine("  ref var entry = ref s_entries[i];    // ref to avoid copy");
        _out.WriteLine("  int tokenCount = entry.TokenCount;   // how many tokens to check");
        _out.WriteLine("  for (int t = 0; t < tokenCount; t++)");
        _out.WriteLine("  {");
        _out.WriteLine("      int start = entry.GetTokenStart(t);          // single shift+mask");
        _out.WriteLine("      int end = (t+1 < tokenCount)");
        _out.WriteLine("          ? entry.GetTokenStart(t+1) - 1           // -1 for the space");
        _out.WriteLine("          : candidate.Length;");
        _out.WriteLine("      var token = candidate.Slice(start, end-start); // zero-alloc slice");
        _out.WriteLine("      // ... subsequence match against query token");
        _out.WriteLine("  }");
        _out.WriteLine("");
        _out.WriteLine("This avoids any string splitting, allocation, or space-scanning");
        _out.WriteLine("during the hot matching loop. The token boundaries are a precomputed");
        _out.WriteLine("lookup table baked into a single 64-bit integer per command.");
        _out.WriteLine("");
        _out.WriteLine("───────────────────────────────────────────────────────────────");
        _out.WriteLine("WHAT A SOURCE GENERATOR WOULD EMIT");
        _out.WriteLine("───────────────────────────────────────────────────────────────");
        _out.WriteLine("");
        _out.WriteLine("In production, a Roslyn source generator would emit this as");
        _out.WriteLine("static readonly data with zero runtime initialization cost:");
        _out.WriteLine("");
        _out.WriteLine("  // All strings pre-lowercased, concatenated, null-separated");
        _out.WriteLine("  // Lives in PE .text section — no heap allocation, no GC pressure");
        _out.WriteLine("  private const string RawCommands = ");
        _out.WriteLine("      \"storage\\0storage account\\0storage account create\\0...\";");
        _out.WriteLine("");
        _out.WriteLine("  // Packed metadata as ReadOnlySpan<byte> — also in .text section");
        _out.WriteLine("  // Each entry: [tokenCount:1][offset0:1][offset1:1]...[offset7:1]");
        _out.WriteLine("  private static ReadOnlySpan<byte> Metadata => new byte[] {");
        _out.WriteLine("      1, 0,0,0,0,0,0,0,0,  // \"storage\" — 1 token at offset 0");
        _out.WriteLine("      2, 0,8,0,0,0,0,0,0,  // \"storage account\" — 2 tokens at 0, 8");
        _out.WriteLine("      3, 0,8,16,0,0,0,0,0, // \"storage account create\" — 3 tokens");
        _out.WriteLine("      // ...");
        _out.WriteLine("  };");
        _out.WriteLine("");
        _out.WriteLine("  // String offsets into RawCommands (to slice out each command)");
        _out.WriteLine("  private static ReadOnlySpan<ushort> Offsets => new ushort[] {");
        _out.WriteLine("      0, 8, 24, ...  // byte offset where each command starts");
        _out.WriteLine("  };");
        _out.WriteLine("");
        _out.WriteLine("  // ReadOnlySpan<byte> backed by static data lives entirely in the");
        _out.WriteLine("  // PE binary's read-only section. No constructor, no heap, no GC.");
        _out.WriteLine("  // The static constructor becomes a no-op.");

        Assert.True(true);
    }

    private void ShowEntry(string command)
    {
        // Find this command in the data
        int idx = -1;
        for (int i = 0; i < CommandData.CommandCount; i++)
        {
            if (CommandData.GetCommandString(i) == command)
            {
                idx = i;
                break;
            }
        }

        if (idx < 0)
        {
            _out.WriteLine($"  (command \"{command}\" not found in dataset)");
            _out.WriteLine("");
            return;
        }

        ref readonly var entry = ref CommandData.GetEntry(idx);
        var cmd = CommandData.GetCommand(idx);

        _out.WriteLine($"  Command: \"{command}\"");
        _out.WriteLine($"  Index:   {idx}");
        _out.WriteLine($"  Entry:   TokenCount={entry.TokenCount}");

        // Show packed representation
        var offsets = new int[entry.TokenCount];
        for (int t = 0; t < entry.TokenCount; t++)
            offsets[t] = entry.GetTokenStart(t);

        _out.WriteLine($"           Token offsets: [{string.Join(", ", offsets)}]");
        _out.WriteLine($"           Packed ulong:  0x{PackedValue(offsets):X16}");
        _out.WriteLine("");

        // Show what each token resolves to
        for (int t = 0; t < entry.TokenCount; t++)
        {
            int start = offsets[t];
            int end = (t + 1 < entry.TokenCount) ? offsets[t + 1] - 1 : cmd.Length;
            var token = cmd.Slice(start, end - start);
            _out.WriteLine($"           Token {t}: offset {start,3} → \"{token.ToString()}\"");
        }

        // Visual: show the string with markers
        _out.WriteLine($"           String: \"{command}\"");
        var markers = new char[command.Length];
        Array.Fill(markers, ' ');
        for (int t = 0; t < entry.TokenCount; t++)
            markers[offsets[t]] = '^';
        _out.WriteLine($"                    {new string(markers)}");
        var labels = new string(' ', command.Length).ToCharArray();
        for (int t = 0; t < entry.TokenCount; t++)
        {
            var label = $"T{t}";
            for (int c = 0; c < label.Length && offsets[t] + c < labels.Length; c++)
                labels[offsets[t] + c] = label[c];
        }
        _out.WriteLine($"                    {new string(labels)}");
        _out.WriteLine("");
    }

    private static ulong PackedValue(int[] offsets)
    {
        ulong packed = 0;
        for (int i = 0; i < offsets.Length; i++)
            packed |= (ulong)(byte)offsets[i] << (i * 8);
        return packed;
    }
}
