using FuzzyMatcher;
using Xunit.Abstractions;

namespace FuzzyMatcher.Tests;

public class PrintResults
{
    private readonly ITestOutputHelper _output;
    public PrintResults(ITestOutputHelper output) => _output = output;

    [Fact]
    public void ShowTopMatches()
    {
        _output.WriteLine($"Total commands: {CommandData.CommandCount}");
        _output.WriteLine("");

        var queries = new[]
        {
            "webpu grp gr",
            "stor acc cre",
            "kv cert del",
            "compute vm list",
            "aks cluster",
            "net vnet show",
            "sql db list",
            "redis show",
        };

        foreach (var q in queries)
        {
            _output.WriteLine($"Query: \"{q}\"");
            var results = CommandMatcher.FindMatches(q, 5);
            for (int i = 0; i < results.Length; i++)
            {
                _output.WriteLine($"  {i + 1}. {CommandData.GetCommandString(results[i].CommandIndex)} (score: {results[i].Score})");
            }
            _output.WriteLine("");
        }
    }
}
