using FuzzyMatcher;

namespace FuzzyMatcher.Tests;

public class CommandMatcherTests
{
    [Fact]
    public void DataLoaded()
    {
        Assert.True(CommandData.CommandCount > 100, $"Expected >100 commands, got {CommandData.CommandCount}");
    }

    [Fact]
    public void ExactMatch_RanksFirst()
    {
        var results = CommandMatcher.FindMatches("storage account create", 5);
        Assert.NotEmpty(results);
        Assert.Equal("storage account create", CommandData.GetCommandString(results[0].CommandIndex));
    }

    [Fact]
    public void PrefixMatch_Works()
    {
        var results = CommandMatcher.FindMatches("stor acc cre", 5);
        Assert.NotEmpty(results);
        // Top result should be a storage account command
        var top = CommandData.GetCommandString(results[0].CommandIndex);
        Assert.StartsWith("storage account", top);
    }

    [Fact]
    public void SubsequenceMatch_Works()
    {
        // "grp" should match "grant-permission" via subsequence (g-r-a-n-t-p -> g,r,p)
        var results = CommandMatcher.FindMatches("webpubsubdata grp", 5);
        Assert.NotEmpty(results);
        var top = CommandData.GetCommandString(results[0].CommandIndex);
        Assert.Contains("webpubsubdata", top);
        Assert.Contains("grant", top);
    }

    [Fact]
    public void NoMatch_ReturnsEmpty()
    {
        var results = CommandMatcher.FindMatches("zzzzz xxxxx yyyyy", 5);
        Assert.Empty(results);
    }

    [Fact]
    public void SingleToken_MatchesServices()
    {
        var results = CommandMatcher.FindMatches("compute", 10);
        Assert.NotEmpty(results);
        // All results should contain "compute"
        foreach (var r in results)
        {
            Assert.Contains("compute", CommandData.GetCommandString(r.CommandIndex));
        }
    }

    [Fact]
    public void ZeroAllocation_SpanApi_Works()
    {
        Span<MatchResult> buffer = stackalloc MatchResult[5];
        int count = CommandMatcher.FindMatches("aks managedcluster list", buffer, 5);
        Assert.True(count > 0);
        Assert.Equal("aks managedcluster list", CommandData.GetCommandString(buffer[0].CommandIndex));
    }

    [Fact]
    public void Results_SortedByScoreDescending()
    {
        var results = CommandMatcher.FindMatches("storage", 10);
        for (int i = 1; i < results.Length; i++)
        {
            Assert.True(results[i - 1].Score >= results[i].Score,
                $"Results not sorted: [{i - 1}]={results[i - 1].Score} < [{i}]={results[i].Score}");
        }
    }

    [Fact]
    public void CaseInsensitive()
    {
        var lower = CommandMatcher.FindMatches("STORAGE ACCOUNT", 3);
        var upper = CommandMatcher.FindMatches("storage account", 3);
        Assert.Equal(lower.Length, upper.Length);
        for (int i = 0; i < lower.Length; i++)
        {
            Assert.Equal(lower[i].CommandIndex, upper[i].CommandIndex);
        }
    }

    [Fact]
    public void HyphenatedToken_MatchesSubsequence()
    {
        // "chknm" should match "check-name" or "check-name-availability"
        var results = CommandMatcher.FindMatches("storage account chknm", 5);
        Assert.NotEmpty(results);
        var top = CommandData.GetCommandString(results[0].CommandIndex);
        Assert.Contains("check-name", top);
    }

    [Fact]
    public void TopN_RespectsLimit()
    {
        Span<MatchResult> buffer = stackalloc MatchResult[3];
        int count = CommandMatcher.FindMatches("list", buffer, 3);
        Assert.True(count <= 3);
    }
}
