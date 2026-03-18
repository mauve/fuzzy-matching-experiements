using AsciiFuzzyBench.Fuzzy;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Order;
using BenchmarkDotNet.Toolchains.NativeAot;

namespace AsciiFuzzyBench.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[Config(typeof(BenchmarkConfig))]
public class FuzzyMatcherBenchmarks
{
    private sealed class BenchmarkConfig : ManualConfig
    {
        public BenchmarkConfig()
        {
            AddJob(Job.ShortRun
                .WithId("JIT"));

            AddJob(Job.ShortRun
                .WithRuntime(NativeAotRuntime.Net10_0)
                .WithToolchain(NativeAotToolchain.Net10_0)
                .WithId("NativeAOT"));
        }
    }

    private static readonly string[] Queries =
    [
        "webpu grp gr",
        "stor acc show",
        "network vnet peering create",
        "keyvault sec set",
        "datafactory pipeline create",
        "eventgrid topic list",
        "dns zone a rec add",
        "cosmos sql db container create",
        "compute vmss update"
    ];

    private readonly BaselineAsciiMatcher _baseline = new();
    private readonly StaticAsciiMatcher _optimized = new();
    private readonly CursorStaticAsciiMatcher _cursorOptimized = new();

    [ParamsSource(nameof(GetQueries))]
    public string Query { get; set; } = string.Empty;

    public IEnumerable<string> GetQueries() => Queries;

    [GlobalSetup]
    public void GlobalSetup()
    {
        Span<SearchResult> top = stackalloc SearchResult[5];
        var count = _optimized.SearchTopK("webpu grp gr", top);
        if (count == 0)
        {
            throw new InvalidOperationException("Smoke query failed to return any match.");
        }

        count = _cursorOptimized.SearchTopK("webpu grp gr", top);
        if (count == 0)
        {
            throw new InvalidOperationException("Cursor smoke query failed to return any match.");
        }
    }

    [Benchmark(Baseline = true)]
    public int BaselineTop1Score()
    {
        Span<SearchResult> top = stackalloc SearchResult[5];
        var count = _baseline.SearchTopK(Query, top);
        return count == 0 ? -1 : top[0].Score;
    }

    [Benchmark]
    public int OptimizedTop1Score()
    {
        Span<SearchResult> top = stackalloc SearchResult[5];
        var count = _optimized.SearchTopK(Query, top);
        return count == 0 ? -1 : top[0].Score;
    }

    [Benchmark]
    public int CursorOptimizedTop1Score()
    {
        Span<SearchResult> top = stackalloc SearchResult[5];
        var count = _cursorOptimized.SearchTopK(Query, top);
        return count == 0 ? -1 : top[0].Score;
    }
}
