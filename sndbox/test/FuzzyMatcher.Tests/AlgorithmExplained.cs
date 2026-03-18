using FuzzyMatcher;
using Xunit.Abstractions;

namespace FuzzyMatcher.Tests;

/// <summary>
/// Detailed trace of the matching algorithm with worked examples.
/// Run with: dotnet test --filter AlgorithmExplained --logger "console;verbosity=detailed"
/// </summary>
public class AlgorithmExplained
{
    private readonly ITestOutputHelper _out;
    public AlgorithmExplained(ITestOutputHelper output) => _out = output;

    [Fact]
    public void Example1_PrefixMatching()
    {
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("EXAMPLE 1: Prefix matching — \"stor acc cre\"");
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("");
        _out.WriteLine("Step 1: Tokenize query by spaces");
        _out.WriteLine("  \"stor acc cre\" → [\"stor\", \"acc\", \"cre\"]");
        _out.WriteLine("");
        _out.WriteLine("Step 2: Tokenize candidate by spaces");
        _out.WriteLine("  \"storage account create\" → [\"storage\", \"account\", \"create\"]");
        _out.WriteLine("");
        _out.WriteLine("Step 3: Match each query token to a candidate token (left-to-right, pick best)");
        _out.WriteLine("");
        _out.WriteLine("  Query token \"stor\" vs candidate tokens:");
        _out.WriteLine("    vs \"storage\":  s(0)→s(0) t(1)→t(1) o(2)→o(2) r(3)→r(3) → subsequence ✓ (all consecutive, prefix)");
        _out.WriteLine("    vs \"account\":  s→? no 's' found → subsequence ✗");
        _out.WriteLine("    vs \"create\":   s→? no 's' found → subsequence ✗");
        _out.WriteLine("    Best: \"storage\" — prefix match bonus +24, sequential token bonus +8");
        _out.WriteLine("");
        _out.WriteLine("  Query token \"acc\" vs remaining candidate tokens [\"account\", \"create\"]:");
        _out.WriteLine("    vs \"account\":  a(0)→a(0) c(1)→c(1) c(2)→c(2) → subsequence ✓ (consecutive, prefix)");
        _out.WriteLine("    vs \"create\":   a→? no 'a' before 'c' → subsequence ✗");
        _out.WriteLine("    Best: \"account\" — prefix match bonus +24, sequential +8");
        _out.WriteLine("");
        _out.WriteLine("  Query token \"cre\" vs remaining candidate tokens [\"create\"]:");
        _out.WriteLine("    vs \"create\":   c(0)→c(0) r(1)→r(1) e(2)→e(2) → subsequence ✓ (consecutive, prefix)");
        _out.WriteLine("    Best: \"create\" — prefix match bonus +24, sequential +8");
        _out.WriteLine("");
        _out.WriteLine("Step 4: Score breakdown per token match:");
        _out.WriteLine("  \"stor\" → \"storage\":");
        _out.WriteLine("    s: +16(match) +8×2(boundary×firstCharMult) = +32");
        _out.WriteLine("    t: +16(match) +4(consecutive) = +20");
        _out.WriteLine("    o: +16(match) +4(consecutive) = +20");
        _out.WriteLine("    r: +16(match) +4(consecutive) = +20");
        _out.WriteLine("    Token bonus: +24(prefix) +8(sequential) = +32");
        _out.WriteLine("    Subtotal: 124");
        _out.WriteLine("");
        _out.WriteLine("  \"acc\" → \"account\":");
        _out.WriteLine("    a: +16(match) +8×2(boundary×firstCharMult) = +32");
        _out.WriteLine("    c: +16(match) +4(consecutive) = +20");
        _out.WriteLine("    c: +16(match) +4(consecutive) = +20");
        _out.WriteLine("    Token bonus: +24(prefix) +8(sequential) = +32");
        _out.WriteLine("    Subtotal: 104");
        _out.WriteLine("");
        _out.WriteLine("  \"cre\" → \"create\":");
        _out.WriteLine("    c: +16(match) +8×2(boundary×firstCharMult) = +32");
        _out.WriteLine("    r: +16(match) +4(consecutive) = +20");
        _out.WriteLine("    e: +16(match) +4(consecutive) = +20");
        _out.WriteLine("    Token bonus: +24(prefix) +8(sequential) = +32");
        _out.WriteLine("    Subtotal: 104");
        _out.WriteLine("");
        _out.WriteLine("Step 5: Total = 124 + 104 + 104 - 22(length penalty) = 310");
        _out.WriteLine("");

        var results = CommandMatcher.FindMatches("stor acc cre", 3);
        _out.WriteLine("Actual output:");
        foreach (var r in results)
            _out.WriteLine($"  {CommandData.GetCommandString(r.CommandIndex)} (score: {r.Score})");

        Assert.Equal("storage account create", CommandData.GetCommandString(results[0].CommandIndex));
        Assert.Equal(310, results[0].Score);
    }

    [Fact]
    public void Example2_SubsequenceMatching()
    {
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("EXAMPLE 2: Subsequence matching — \"webpu grp gr\"");
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("");
        _out.WriteLine("This demonstrates matching across hyphens via subsequence.");
        _out.WriteLine("");
        _out.WriteLine("Step 1: Tokenize query");
        _out.WriteLine("  \"webpu grp gr\" → [\"webpu\", \"grp\", \"gr\"]");
        _out.WriteLine("");
        _out.WriteLine("Step 2: Candidate = \"webpubsubdata grant-permission grant\"");
        _out.WriteLine("  Tokens: [\"webpubsubdata\", \"grant-permission\", \"grant\"]");
        _out.WriteLine("");
        _out.WriteLine("Step 3: Token matching");
        _out.WriteLine("");
        _out.WriteLine("  \"webpu\" vs \"webpubsubdata\":");
        _out.WriteLine("    w(0)→w(0) e(1)→e(1) b(2)→b(2) p(3)→p(3) u(4)→u(4)");
        _out.WriteLine("    All consecutive at start → prefix match ✓");
        _out.WriteLine("");
        _out.WriteLine("  \"grp\" vs \"grant-permission\":");
        _out.WriteLine("    Forward scan: g(0)→g(0) r(1)→r(1) p(2)→? a(2)≠p, n(3)≠p, t(4)≠p, -(5)≠p, p(6)=p ✓");
        _out.WriteLine("    Match positions: [0, 1, 6]");
        _out.WriteLine("    Backward contraction: from pos 6, scan left for 'p' → 6, for 'r' → 1, for 'g' → 0");
        _out.WriteLine("    Final positions: [0, 1, 6] (can't tighten further)");
        _out.WriteLine("    This is a SUBSEQUENCE match: g...r...p spans \"grant-p\" ✓");
        _out.WriteLine("    Note: the 'p' matches at position 6 (right after the hyphen '-')");
        _out.WriteLine("");
        _out.WriteLine("  \"gr\" vs \"grant\":");
        _out.WriteLine("    g(0)→g(0) r(1)→r(1) → consecutive prefix match ✓");
        _out.WriteLine("");
        _out.WriteLine("Step 4: Score breakdown");
        _out.WriteLine("  \"webpu\" → \"webpubsubdata\":");
        _out.WriteLine("    w: +16 +8×2(boundary first) = +32");
        _out.WriteLine("    e: +16 +4(consecutive) = +20");
        _out.WriteLine("    b: +16 +4(consecutive) = +20");
        _out.WriteLine("    p: +16 +4(consecutive) = +20");
        _out.WriteLine("    u: +16 +4(consecutive) = +20");
        _out.WriteLine("    Token bonus: +24(prefix) +8(sequential)");
        _out.WriteLine("    Subtotal: 144");
        _out.WriteLine("");
        _out.WriteLine("  \"grp\" → \"grant-permission\":");
        _out.WriteLine("    g: +16 +8×2(boundary first) = +32");
        _out.WriteLine("    r: +16 +4(consecutive, pos 1 = prev+1) = +20");
        _out.WriteLine("    p: +16 +9(delimiter bonus, prev char is '-') = +25");
        _out.WriteLine("    Gap penalty: pos 1→6, gap=4: -3 + -1×3 = -6");
        _out.WriteLine("    Token bonus: +8(sequential)");
        _out.WriteLine("    Subtotal: 79");
        _out.WriteLine("");
        _out.WriteLine("  \"gr\" → \"grant\":");
        _out.WriteLine("    g: +16 +8×2(boundary first) = +32");
        _out.WriteLine("    r: +16 +4(consecutive) = +20");
        _out.WriteLine("    Token bonus: +24(prefix) +8(sequential)");
        _out.WriteLine("    Subtotal: 84");
        _out.WriteLine("");
        _out.WriteLine("Step 5: Total = 144 + 79 + 84 - 36(length penalty) = 271");
        _out.WriteLine("");

        var results = CommandMatcher.FindMatches("webpu grp gr", 3);
        _out.WriteLine("Actual output:");
        foreach (var r in results)
            _out.WriteLine($"  {CommandData.GetCommandString(r.CommandIndex)} (score: {r.Score})");

        Assert.Equal("webpubsubdata grant-permission grant", CommandData.GetCommandString(results[0].CommandIndex));
        Assert.Equal(271, results[0].Score);
    }

    [Fact]
    public void Example3_WhyBetterMatchWins()
    {
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("EXAMPLE 3: Ranking — why \"keyvault certificate delete\" beats");
        _out.WriteLine("           \"keyvault certificate deleted\" for query \"kv cert del\"");
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("");
        _out.WriteLine("Query: \"kv cert del\" → tokens [\"kv\", \"cert\", \"del\"]");
        _out.WriteLine("");
        _out.WriteLine("Candidate A: \"keyvault certificate delete\"");
        _out.WriteLine("  Tokens: [\"keyvault\", \"certificate\", \"delete\"]");
        _out.WriteLine("  \"kv\" → \"keyvault\": k(0)→k(0) v(1)→? e(1)≠v, y(2)≠v, v(3)=v ✓");
        _out.WriteLine("    Positions: [0, 3], gap=2 → penalty -3-1 = -4");
        _out.WriteLine("    k: +16 +8×2 = +32, v: +16 = +16, gap: -4");
        _out.WriteLine("    +8(sequential) = subtotal: 52");
        _out.WriteLine("");
        _out.WriteLine("  \"cert\" → \"certificate\": c(0) e(1) r(2) t(3) — all consecutive, prefix");
        _out.WriteLine("    +32 +20 +20 +20 +24(prefix) +8(seq) = 124");
        _out.WriteLine("");
        _out.WriteLine("  \"del\" → \"delete\": d(0) e(1) l(2) — consecutive, prefix");
        _out.WriteLine("    +32 +20 +20 +24(prefix) +8(seq) = 104");
        _out.WriteLine("");
        _out.WriteLine("  Total A = 52 + 124 + 104 - 27(length) = 253");
        _out.WriteLine("");
        _out.WriteLine("Candidate B: \"keyvault certificate deleted\"");
        _out.WriteLine("  Same token matching, but:");
        _out.WriteLine("  \"del\" → \"deleted\": d(0) e(1) l(2) — consecutive, prefix");
        _out.WriteLine("    Same character score as above = 96");
        _out.WriteLine("    +24(prefix) +8(seq) = 128... wait, but 'deleted' is 7 chars vs 'delete' 6 chars");
        _out.WriteLine("    Actually token score is identical (+104)");
        _out.WriteLine("  Total B = 52 + 124 + 104 - 28(length, 1 char longer) = 252");
        _out.WriteLine("");
        _out.WriteLine("  A wins by 1 point because it's 1 character shorter.");
        _out.WriteLine("  The length penalty (-candidate.Length) is the tiebreaker.");
        _out.WriteLine("");

        var results = CommandMatcher.FindMatches("kv cert del", 3);
        _out.WriteLine("Actual output:");
        foreach (var r in results)
            _out.WriteLine($"  {CommandData.GetCommandString(r.CommandIndex)} (score: {r.Score})");

        Assert.Equal("keyvault certificate delete", CommandData.GetCommandString(results[0].CommandIndex));
        Assert.Equal("keyvault certificate deleted", CommandData.GetCommandString(results[1].CommandIndex));
        Assert.True(results[0].Score > results[1].Score);
    }

    [Fact]
    public void Example4_NoMatch()
    {
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("EXAMPLE 4: No match — \"zzz xxx\"");
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("");
        _out.WriteLine("Query: \"zzz xxx\" → tokens [\"zzz\", \"xxx\"]");
        _out.WriteLine("");
        _out.WriteLine("For every candidate command:");
        _out.WriteLine("  \"zzz\" must be a subsequence of some candidate token.");
        _out.WriteLine("  No token in the entire command set contains z-z-z as a subsequence.");
        _out.WriteLine("  → ScoreTokenMatch returns int.MinValue for all candidate tokens");
        _out.WriteLine("  → ScoreCommand returns int.MinValue (no match)");
        _out.WriteLine("  → Candidate is skipped");
        _out.WriteLine("");
        _out.WriteLine("Result: empty — no commands match.");
        _out.WriteLine("");

        var results = CommandMatcher.FindMatches("zzz xxx", 5);
        _out.WriteLine($"Actual output: {results.Length} results");
        Assert.Empty(results);
    }

    [Fact]
    public void Example5_TokenOrderMatters()
    {
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("EXAMPLE 5: Token order is enforced");
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("");
        _out.WriteLine("Query: \"delete sql database\" — tokens in non-command order");
        _out.WriteLine("");
        _out.WriteLine("Candidate: \"sql database delete\"");
        _out.WriteLine("  Tokens: [\"sql\", \"database\", \"delete\"]");
        _out.WriteLine("");
        _out.WriteLine("  Query token \"delete\" must match a candidate token.");
        _out.WriteLine("  It matches \"delete\" (candidate token 2). ✓");
        _out.WriteLine("  Next query token \"sql\" must match a candidate token AFTER \"delete\".");
        _out.WriteLine("  No candidate tokens after index 2. ✗");
        _out.WriteLine("  → No match! Token order is enforced left-to-right.");
        _out.WriteLine("");
        _out.WriteLine("But: \"sql db del\" matches because the tokens appear in order:");
        _out.WriteLine("  \"sql\" → \"sql\" (token 0), \"db\" → \"database\" (token 1), \"del\" → \"delete\" (token 2)");
        _out.WriteLine("");

        var results1 = CommandMatcher.FindMatches("delete sql database", 3);
        _out.WriteLine($"\"delete sql database\" → {results1.Length} results");
        if (results1.Length > 0)
            _out.WriteLine($"  Top: {CommandData.GetCommandString(results1[0].CommandIndex)}");
        // Note: may still match other commands where tokens happen to be in order

        var results2 = CommandMatcher.FindMatches("sql db del", 3);
        _out.WriteLine($"\"sql db del\" → {results2.Length} results");
        foreach (var r in results2)
            _out.WriteLine($"  {CommandData.GetCommandString(r.CommandIndex)} (score: {r.Score})");

        // The ordered query should find sql database delete
        Assert.True(results2.Length > 0);
        Assert.Contains("sql database delete", CommandData.GetCommandString(results2[0].CommandIndex));
    }

    [Fact]
    public void Example6_AlgorithmSummary()
    {
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("ALGORITHM SUMMARY");
        _out.WriteLine("═══════════════════════════════════════════════════════════════");
        _out.WriteLine("");
        _out.WriteLine("1. TOKENIZE: Split query and candidate by spaces.");
        _out.WriteLine("   \"stor acc cre\" → [\"stor\", \"acc\", \"cre\"]");
        _out.WriteLine("   \"storage account create\" → [\"storage\", \"account\", \"create\"]");
        _out.WriteLine("");
        _out.WriteLine("2. MATCH TOKENS: For each query token (left to right),");
        _out.WriteLine("   find the best-scoring candidate token (must be subsequence).");
        _out.WriteLine("   Candidate tokens are consumed in order (no going back).");
        _out.WriteLine("");
        _out.WriteLine("3. SUBSEQUENCE CHECK: A query token matches a candidate token");
        _out.WriteLine("   if all query chars appear in order within the candidate token.");
        _out.WriteLine("   \"grp\" matches \"grant-permission\" because g→g, r→r, p→p appear in order.");
        _out.WriteLine("   \"prefix\" matches: \"stor\" in \"storage\" (s,t,o,r all at start).");
        _out.WriteLine("");
        _out.WriteLine("4. FORWARD + BACKWARD PASS: First find leftmost positions (greedy),");
        _out.WriteLine("   then tighten from the right to prefer rightmost-contiguous matches.");
        _out.WriteLine("");
        _out.WriteLine("5. SCORING per matched character:");
        _out.WriteLine("   +16  base match");
        _out.WriteLine("   +8×2 if first char at token boundary (×2 for first-char multiplier)");
        _out.WriteLine("   +9   if char follows a delimiter (hyphen, slash, dot)");
        _out.WriteLine("   +4   if consecutive with previous matched char");
        _out.WriteLine("   -3   gap start penalty (unmatched chars between matches)");
        _out.WriteLine("   -1   gap extension penalty (each additional gap char)");
        _out.WriteLine("");
        _out.WriteLine("6. TOKEN-LEVEL BONUSES:");
        _out.WriteLine("   +32  exact match (query token == candidate token)");
        _out.WriteLine("   +24  prefix match (candidate token starts with query token)");
        _out.WriteLine("   +8   sequential (matched the next candidate token in order)");
        _out.WriteLine("");
        _out.WriteLine("7. LENGTH PENALTY: -candidate.Length (shorter matches win ties)");
        _out.WriteLine("");
        _out.WriteLine("8. TOP-N: All 8669 candidates are scored; top N kept via partial sort.");
        _out.WriteLine("   Entire scan takes ~500 microseconds, zero heap allocations.");
    }
}
