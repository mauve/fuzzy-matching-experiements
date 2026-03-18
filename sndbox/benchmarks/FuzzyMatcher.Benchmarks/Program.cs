using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using FuzzyMatcher;

if (args.Contains("--cold"))
{
    ColdStartBenchmark.Run();
    return;
}

var config = DefaultConfig.Instance
    .AddJob(Job.Default.WithId("Default"))
    .HideColumns(Column.EnvironmentVariables, Column.RatioSD);

BenchmarkRunner.Run<LayoutComparison>(config);

/// <summary>
/// Head-to-head: string[] vs single contiguous string.
/// Same algorithm, same scoring — only the data layout differs.
/// </summary>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkDotNet.Configs.BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class LayoutComparison
{
    // Force both static inits before benchmarks
    private static readonly int _countA = CommandData.CommandCount;
    private static readonly int _countB = CommandDataContiguous.CommandCount;

    // --- String array layout ---

    [BenchmarkCategory("Full query"), Benchmark(Baseline = true, Description = "string[]")]
    public int StringArray_Full()
    {
        Span<MatchResult> r = stackalloc MatchResult[10];
        return CommandMatcher.FindMatches("webpu grp gr", r, 10);
    }

    [BenchmarkCategory("Short query"), Benchmark(Baseline = true, Description = "string[]")]
    public int StringArray_Short()
    {
        Span<MatchResult> r = stackalloc MatchResult[10];
        return CommandMatcher.FindMatches("stor", r, 10);
    }

    [BenchmarkCategory("Medium query"), Benchmark(Baseline = true, Description = "string[]")]
    public int StringArray_Medium()
    {
        Span<MatchResult> r = stackalloc MatchResult[10];
        return CommandMatcher.FindMatches("compute vm", r, 10);
    }

    [BenchmarkCategory("No match"), Benchmark(Baseline = true, Description = "string[]")]
    public int StringArray_NoMatch()
    {
        Span<MatchResult> r = stackalloc MatchResult[10];
        return CommandMatcher.FindMatches("zzzzz xxxxx", r, 10);
    }

    // --- Contiguous single-string layout ---

    [BenchmarkCategory("Full query"), Benchmark(Description = "contiguous")]
    public int Contiguous_Full()
    {
        Span<MatchResult> r = stackalloc MatchResult[10];
        return CommandMatcherContiguous.FindMatches("webpu grp gr", r, 10);
    }

    [BenchmarkCategory("Short query"), Benchmark(Description = "contiguous")]
    public int Contiguous_Short()
    {
        Span<MatchResult> r = stackalloc MatchResult[10];
        return CommandMatcherContiguous.FindMatches("stor", r, 10);
    }

    [BenchmarkCategory("Medium query"), Benchmark(Description = "contiguous")]
    public int Contiguous_Medium()
    {
        Span<MatchResult> r = stackalloc MatchResult[10];
        return CommandMatcherContiguous.FindMatches("compute vm", r, 10);
    }

    [BenchmarkCategory("No match"), Benchmark(Description = "contiguous")]
    public int Contiguous_NoMatch()
    {
        Span<MatchResult> r = stackalloc MatchResult[10];
        return CommandMatcherContiguous.FindMatches("zzzzz xxxxx", r, 10);
    }
}
