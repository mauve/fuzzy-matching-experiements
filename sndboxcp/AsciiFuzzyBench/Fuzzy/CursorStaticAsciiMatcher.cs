namespace AsciiFuzzyBench.Fuzzy;

internal sealed class CursorStaticAsciiMatcher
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
            out var queryMask);

        if (queryTokenCount == 0)
        {
            return 0;
        }

        var normalizedQuery = queryBuffer[..normalizedLength];
        var resultCount = 0;
        var commandTokenStart = 0;

        for (var commandId = 0; commandId < CommandCorpus.CommandCount; commandId++)
        {
            var commandTokenCount = CommandCorpus.CommandTokenCounts[commandId];

            if ((CommandCorpus.CommandMasks[commandId] & queryMask) == queryMask)
            {
                var score = OptimizedMatcherScoring.ScoreCommand(
                    CommandCorpus.CommandOffsets[commandId],
                    commandTokenStart,
                    commandTokenCount,
                    normalizedQuery,
                    queryTokenStarts[..queryTokenCount],
                    queryTokenLengths[..queryTokenCount],
                    queryTokenMasks[..queryTokenCount]);

                if (score != int.MinValue)
                {
                    MatcherUtilities.InsertTopK(topResults, ref resultCount, commandId, score);
                }
            }

            commandTokenStart += commandTokenCount;
        }

        return resultCount;
    }
}
