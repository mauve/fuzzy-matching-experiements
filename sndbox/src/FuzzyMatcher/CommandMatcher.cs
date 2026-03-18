using System.Runtime.CompilerServices;

namespace FuzzyMatcher;

/// <summary>
/// Zero-allocation fuzzy command matcher using token-subsequence matching
/// with FZF-style scoring. All hot-path methods avoid heap allocations.
/// </summary>
public static class CommandMatcher
{
    // Scoring constants
    private const int ScoreMatch = 16;
    private const int ScoreGapStart = -3;
    private const int ScoreGapExtension = -1;
    private const int BonusBoundary = 8;
    private const int BonusBoundaryDelimiter = 9;
    private const int BonusConsecutive = 4;
    private const int BonusFirstCharMultiplier = 2;
    private const int BonusExactTokenMatch = 32;
    private const int BonusTokenPrefix = 24;
    private const int BonusTokenSequential = 8;

    /// <summary>
    /// Find top-N matches. Zero-allocation if caller provides the spans.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static int FindMatches(ReadOnlySpan<char> query, Span<MatchResult> results, int maxResults = 10)
    {
        // Lowercase the query on stack
        Span<char> queryLower = stackalloc char[Math.Min(query.Length, 128)];
        int queryLen = Math.Min(query.Length, 128);
        for (int i = 0; i < queryLen; i++)
            queryLower[i] = AsciiToLower(query[i]);
        var querySpan = queryLower.Slice(0, queryLen);

        int count = CommandData.CommandCount;
        int resultCount = 0;

        for (int i = 0; i < count; i++)
        {
            int score = ScoreCommand(querySpan, i);
            if (score > int.MinValue)
            {
                if (resultCount < results.Length)
                {
                    results[resultCount++] = new MatchResult(i, score);
                }
                else
                {
                    // Find min score in results, replace if current is better
                    int minIdx = 0;
                    int minScore = results[0].Score;
                    for (int j = 1; j < results.Length; j++)
                    {
                        if (results[j].Score < minScore)
                        {
                            minScore = results[j].Score;
                            minIdx = j;
                        }
                    }
                    if (score > minScore)
                    {
                        results[minIdx] = new MatchResult(i, score);
                    }
                }
            }
        }

        int limit = Math.Min(maxResults, Math.Min(resultCount, results.Length));

        // Partial sort: put top-N in order
        for (int i = 0; i < limit; i++)
        {
            int bestIdx = i;
            for (int j = i + 1; j < Math.Min(resultCount, results.Length); j++)
            {
                if (results[j].Score > results[bestIdx].Score)
                    bestIdx = j;
            }
            if (bestIdx != i)
                (results[i], results[bestIdx]) = (results[bestIdx], results[i]);
        }

        return limit;
    }

    /// <summary>
    /// Convenience overload that allocates the result array.
    /// </summary>
    public static MatchResult[] FindMatches(ReadOnlySpan<char> query, int maxResults = 10)
    {
        Span<MatchResult> buffer = stackalloc MatchResult[maxResults];
        int count = FindMatches(query, buffer, maxResults);
        var results = new MatchResult[count];
        buffer.Slice(0, count).CopyTo(results);
        return results;
    }

    /// <summary>
    /// Score a full query against a candidate command.
    /// Returns int.MinValue if no match.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static int ScoreCommand(ReadOnlySpan<char> queryLower, int commandIndex)
    {
        var candidate = CommandData.GetCommand(commandIndex);
        ref readonly var entry = ref CommandData.GetEntry(commandIndex);

        // Tokenize query without allocation
        Span<int> qTokenStarts = stackalloc int[8];
        Span<int> qTokenLengths = stackalloc int[8];
        int qTokenCount = TokenizeQuery(queryLower, qTokenStarts, qTokenLengths);
        if (qTokenCount == 0) return int.MinValue;

        int candidateTokenIdx = 0;
        int totalScore = 0;

        for (int qt = 0; qt < qTokenCount; qt++)
        {
            var queryToken = queryLower.Slice(qTokenStarts[qt], qTokenLengths[qt]);
            int bestScore = int.MinValue;
            int bestCt = -1;

            // Try each remaining candidate token
            for (int ct = candidateTokenIdx; ct < entry.TokenCount; ct++)
            {
                var candidateToken = GetCandidateToken(candidate, entry, ct);
                int tokenScore = ScoreTokenMatch(queryToken, candidateToken);

                if (tokenScore > bestScore)
                {
                    bestScore = tokenScore;
                    bestCt = ct;
                }
            }

            if (bestCt < 0) return int.MinValue; // unmatched query token

            // Token-level bonuses
            var matchedToken = GetCandidateToken(candidate, entry, bestCt);
            if (queryToken.SequenceEqual(matchedToken))
                bestScore += BonusExactTokenMatch;
            else if (matchedToken.StartsWith(queryToken))
                bestScore += BonusTokenPrefix;

            if (bestCt == candidateTokenIdx)
                bestScore += BonusTokenSequential;

            totalScore += bestScore;
            candidateTokenIdx = bestCt + 1;
        }

        // Length tiebreaker: shorter candidates preferred
        totalScore -= candidate.Length;

        return totalScore;
    }

    /// <summary>
    /// Score a single query token as a subsequence of a candidate token.
    /// Returns int.MinValue if not a subsequence.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ScoreTokenMatch(ReadOnlySpan<char> queryToken, ReadOnlySpan<char> candidateToken)
    {
        int m = queryToken.Length;
        int n = candidateToken.Length;
        if (m == 0 || m > n) return int.MinValue;

        // Forward pass: find leftmost match positions
        Span<int> matchPos = stackalloc int[Math.Min(m, 32)];
        if (m > 32) return int.MinValue; // safety limit

        int qi = 0;
        for (int ci = 0; ci < n && qi < m; ci++)
        {
            if (AsciiToLower(candidateToken[ci]) == queryToken[qi])
            {
                matchPos[qi] = ci;
                qi++;
            }
        }
        if (qi < m) return int.MinValue;

        // Backward contraction: tighten the match window
        qi = m - 1;
        for (int ci = matchPos[m - 1]; ci >= 0 && qi >= 0; ci--)
        {
            if (AsciiToLower(candidateToken[ci]) == queryToken[qi])
            {
                matchPos[qi] = ci;
                qi--;
            }
        }

        // Compute score
        int score = 0;
        int prevPos = -1;

        for (int i = 0; i < m; i++)
        {
            int pos = matchPos[i];
            score += ScoreMatch;

            // Boundary bonus
            int bonus = ComputeBoundaryBonus(candidateToken, pos);
            if (i == 0) bonus *= BonusFirstCharMultiplier;
            score += bonus;

            // Consecutive bonus
            if (prevPos >= 0 && pos == prevPos + 1)
            {
                score += BonusConsecutive;
            }

            // Gap penalty
            if (prevPos >= 0)
            {
                int gap = pos - prevPos - 1;
                if (gap > 0)
                    score += ScoreGapStart + ScoreGapExtension * (gap - 1);
            }

            prevPos = pos;
        }

        return score;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ComputeBoundaryBonus(ReadOnlySpan<char> token, int pos)
    {
        if (pos == 0) return BonusBoundary;
        char prev = token[pos - 1];
        if (prev == '-' || prev == '/' || prev == '.') return BonusBoundaryDelimiter;
        return 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static char AsciiToLower(char c) =>
        (char)(c | (((uint)(c - 'A') <= 'Z' - 'A') ? 0x20u : 0u));

    /// <summary>
    /// Tokenize a query by spaces, writing start/length into caller-provided spans.
    /// Returns number of tokens found.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int TokenizeQuery(ReadOnlySpan<char> query, Span<int> starts, Span<int> lengths)
    {
        int count = 0;
        int i = 0;
        int maxTokens = starts.Length;

        while (i < query.Length && count < maxTokens)
        {
            // Skip spaces
            while (i < query.Length && query[i] == ' ') i++;
            if (i >= query.Length) break;

            int start = i;
            while (i < query.Length && query[i] != ' ') i++;

            starts[count] = start;
            lengths[count] = i - start;
            count++;
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ReadOnlySpan<char> GetCandidateToken(ReadOnlySpan<char> candidate,
        in CommandData.CommandEntry entry, int tokenIndex)
    {
        int start = entry.GetTokenStart(tokenIndex);
        int end = tokenIndex + 1 < entry.TokenCount
            ? entry.GetTokenStart(tokenIndex + 1) - 1
            : candidate.Length;
        return candidate.Slice(start, end - start);
    }
}

public readonly struct MatchResult : IComparable<MatchResult>
{
    public readonly int CommandIndex;
    public readonly int Score;

    public MatchResult(int commandIndex, int score)
    {
        CommandIndex = commandIndex;
        Score = score;
    }

    /// <summary>Descending by score for sorting.</summary>
    public int CompareTo(MatchResult other) => other.Score.CompareTo(Score);

    public override string ToString() => $"[{CommandIndex}] {CommandData.GetCommandString(CommandIndex)} (score: {Score})";
}
