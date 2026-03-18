namespace AsciiFuzzyBench.Fuzzy;

internal static class OptimizedMatcherScoring
{
    public static int ScoreCommand(
        int commandOffset,
        int commandTokenStart,
        int commandTokenCount,
        ReadOnlySpan<byte> normalizedQuery,
        ReadOnlySpan<int> queryTokenStarts,
        ReadOnlySpan<byte> queryTokenLengths,
        ReadOnlySpan<uint> queryTokenMasks)
    {
        var commandTokenCursor = commandTokenStart;
        var commandTokenEnd = commandTokenStart + commandTokenCount;
        var totalScore = 0;

        for (var qi = 0; qi < queryTokenStarts.Length; qi++)
        {
            var queryToken = normalizedQuery.Slice(queryTokenStarts[qi], queryTokenLengths[qi]);
            var queryTokenMask = queryTokenMasks[qi];
            var matched = false;

            while (commandTokenCursor < commandTokenEnd)
            {
                var tokenIndex = commandTokenCursor++;
                if ((CommandCorpus.TokenMasks[tokenIndex] & queryTokenMask) != queryTokenMask)
                {
                    continue;
                }

                var tokenOffset = commandOffset + CommandCorpus.TokenLocalOffsets[tokenIndex];
                var tokenLength = CommandCorpus.TokenLengths[tokenIndex];
                var commandToken = CommandCorpus.Blob.AsSpan(tokenOffset, tokenLength);

                if (!AsciiScoring.TryScoreSubsequence(commandToken, queryToken, out var tokenScore))
                {
                    continue;
                }

                totalScore += tokenScore;
                matched = true;
                break;
            }

            if (!matched)
            {
                return int.MinValue;
            }
        }

        totalScore += 32 - (commandTokenCount - queryTokenStarts.Length) * 3;
        return totalScore;
    }
}
