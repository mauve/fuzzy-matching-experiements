namespace AsciiFuzzyBench.Fuzzy;

internal struct SearchResult
{
    public int CommandId;
    public int Score;

    public SearchResult(int commandId, int score)
    {
        CommandId = commandId;
        Score = score;
    }
}
