namespace AsciiFuzzyBench.Fuzzy;

internal sealed class StaticAsciiMatcher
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

        for (var commandId = 0; commandId < CommandCorpus.CommandCount; commandId++)
        {
            if ((CommandCorpus.CommandMasks[commandId] & queryMask) != queryMask)
            {
                continue;
            }

            var score = OptimizedMatcherScoring.ScoreCommand(
                CommandCorpus.CommandOffsets[commandId],
                CommandCorpus.CommandTokenStarts[commandId],
                CommandCorpus.CommandTokenCounts[commandId],
                normalizedQuery,
                queryTokenStarts[..queryTokenCount],
                queryTokenLengths[..queryTokenCount],
                queryTokenMasks[..queryTokenCount]);

            if (score == int.MinValue)
            {
                continue;
            }

            MatcherUtilities.InsertTopK(topResults, ref resultCount, commandId, score);
        }

        return resultCount;
    }
}
