namespace AsciiFuzzyBench.Fuzzy;

internal static class MatcherUtilities
{
    public static void InsertTopK(Span<SearchResult> top, ref int count, int commandId, int score)
    {
        if (top.IsEmpty)
        {
            return;
        }

        if (count == top.Length && score <= top[count - 1].Score)
        {
            return;
        }

        var writeIndex = count < top.Length ? count : top.Length - 1;
        if (count < top.Length)
        {
            count++;
        }

        while (writeIndex > 0 && top[writeIndex - 1].Score < score)
        {
            top[writeIndex] = top[writeIndex - 1];
            writeIndex--;
        }

        top[writeIndex] = new SearchResult(commandId, score);
    }
}
