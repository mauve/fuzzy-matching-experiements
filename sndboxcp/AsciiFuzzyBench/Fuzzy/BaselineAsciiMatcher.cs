namespace AsciiFuzzyBench.Fuzzy;

internal sealed class BaselineAsciiMatcher
{
    public int SearchTopK(ReadOnlySpan<char> query, Span<SearchResult> topResults)
    {
        topResults.Clear();
        if (topResults.IsEmpty || query.IsEmpty)
        {
            return 0;
        }

        Span<byte> queryBuffer = stackalloc byte[query.Length];
        Span<int> queryTokenStarts = stackalloc int[AsciiQueryParser.MaxTokenCount];
        Span<byte> queryTokenLengths = stackalloc byte[AsciiQueryParser.MaxTokenCount];
        Span<uint> queryTokenMasks = stackalloc uint[AsciiQueryParser.MaxTokenCount];

        var queryTokenCount = AsciiQueryParser.NormalizeAndTokenize(
            query,
            queryBuffer,
            queryTokenStarts,
            queryTokenLengths,
            queryTokenMasks,
            out var normalizedLength,
            out _);

        if (queryTokenCount == 0)
        {
            return 0;
        }

        var normalizedQuery = queryBuffer[..normalizedLength];
        var resultCount = 0;

        for (var commandId = 0; commandId < CommandCorpus.CommandCount; commandId++)
        {
            var command = CommandCorpus.GetCommandBytes(commandId);
            var score = ScoreCommand(command, normalizedQuery, queryTokenStarts[..queryTokenCount], queryTokenLengths[..queryTokenCount]);
            if (score == int.MinValue)
            {
                continue;
            }

            MatcherUtilities.InsertTopK(topResults, ref resultCount, commandId, score);
        }

        return resultCount;
    }

    private static int ScoreCommand(
        ReadOnlySpan<byte> command,
        ReadOnlySpan<byte> normalizedQuery,
        ReadOnlySpan<int> queryTokenStarts,
        ReadOnlySpan<byte> queryTokenLengths)
    {
        var commandTokenCursor = 0;
        var totalScore = 0;

        for (var qi = 0; qi < queryTokenStarts.Length; qi++)
        {
            var queryToken = normalizedQuery.Slice(queryTokenStarts[qi], queryTokenLengths[qi]);
            var matched = false;

            while (TryReadNextToken(command, ref commandTokenCursor, out var commandToken))
            {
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

        return totalScore;
    }

    private static bool TryReadNextToken(ReadOnlySpan<byte> command, ref int cursor, out ReadOnlySpan<byte> token)
    {
        while (cursor < command.Length && command[cursor] == (byte)' ')
        {
            cursor++;
        }

        if (cursor >= command.Length)
        {
            token = default;
            return false;
        }

        var start = cursor;
        while (cursor < command.Length && command[cursor] != (byte)' ')
        {
            cursor++;
        }

        token = command.Slice(start, cursor - start);
        return true;
    }
}
