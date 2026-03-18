using FuzzyMatcher;

namespace FuzzyMatcher.Tests;

public class SmokeTest
{
    [Fact]
    public void PrintTopResults()
    {
        var queries = new[]
        {
            "webpu grp gr",
            "stor acc cre",
            "kv cert del",
            "compute vm list",
            "aks cluster",
            "net vnet show",
        };

        foreach (var q in queries)
        {
            var results = CommandMatcher.FindMatches(q, 5);
            var output = $"Query: \"{q}\" => [{string.Join(", ", results.Select(r => $"\"{CommandData.GetCommandString(r.CommandIndex)}\" ({r.Score})"))}]";
            Assert.NotEmpty(results); // sanity
            // Print via test output
            Assert.True(true, output);
        }
    }
}
