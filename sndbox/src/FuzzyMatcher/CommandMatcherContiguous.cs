using System.Runtime.CompilerServices;

namespace FuzzyMatcher;

/// <summary>
/// Same algorithm as CommandMatcher, but reads from the contiguous single-string layout.
/// </summary>
public static class CommandMatcherContiguous
{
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

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static int FindMatches(ReadOnlySpan<char> query, Span<MatchResult> results, int maxResults = 10)
    {
        Span<char> queryLower = stackalloc char[Math.Min(query.Length, 128)];
        int queryLen = Math.Min(query.Length, 128);
        for (int i = 0; i < queryLen; i++)
            queryLower[i] = AsciiToLower(query[i]);
        var querySpan = queryLower.Slice(0, queryLen);

        int count = CommandDataContiguous.CommandCount;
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
                        results[minIdx] = new MatchResult(i, score);
                }
            }
        }

        int limit = Math.Min(maxResults, Math.Min(resultCount, results.Length));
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

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static int ScoreCommand(ReadOnlySpan<char> queryLower, int commandIndex)
    {
        var candidate = CommandDataContiguous.GetCommand(commandIndex);
        ref readonly var entry = ref CommandDataContiguous.GetEntry(commandIndex);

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

            if (bestCt < 0) return int.MinValue;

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

        totalScore -= candidate.Length;
        return totalScore;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ScoreTokenMatch(ReadOnlySpan<char> queryToken, ReadOnlySpan<char> candidateToken)
    {
        int m = queryToken.Length;
        int n = candidateToken.Length;
        if (m == 0 || m > n) return int.MinValue;

        Span<int> matchPos = stackalloc int[Math.Min(m, 32)];
        if (m > 32) return int.MinValue;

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

        qi = m - 1;
        for (int ci = matchPos[m - 1]; ci >= 0 && qi >= 0; ci--)
        {
            if (AsciiToLower(candidateToken[ci]) == queryToken[qi])
            {
                matchPos[qi] = ci;
                qi--;
            }
        }

        int score = 0;
        int prevPos = -1;
        for (int i = 0; i < m; i++)
        {
            int pos = matchPos[i];
            score += ScoreMatch;
            int bonus = ComputeBoundaryBonus(candidateToken, pos);
            if (i == 0) bonus *= BonusFirstCharMultiplier;
            score += bonus;
            if (prevPos >= 0 && pos == prevPos + 1)
                score += BonusConsecutive;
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int TokenizeQuery(ReadOnlySpan<char> query, Span<int> starts, Span<int> lengths)
    {
        int count = 0;
        int i = 0;
        int maxTokens = starts.Length;
        while (i < query.Length && count < maxTokens)
        {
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
        in CommandDataContiguous.ContiguousEntry entry, int tokenIndex)
    {
        int start = entry.GetTokenStart(tokenIndex);
        int end = tokenIndex + 1 < entry.TokenCount
            ? entry.GetTokenStart(tokenIndex + 1) - 1
            : candidate.Length;
        return candidate.Slice(start, end - start);
    }
}
