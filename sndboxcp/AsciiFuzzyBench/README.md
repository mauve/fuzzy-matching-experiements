# AsciiFuzzyBench

Micro-benchmark project for an allocation-conscious fuzzy matcher over a static CLI command corpus (`8669` commands).

The matcher is optimized for cold start and steady-state throughput:

- precomputed static corpus data (`Fuzzy/CommandCorpus.generated.cs`)
- packed ASCII command blob + offset tables
- per-command/per-token character masks (letters, `-`, and `2`/`3`)
- token-order subsequence scoring
- `stackalloc`-based top-K selection (no per-query heap allocations)

## Project layout

- `Program.cs` - benchmark entrypoint, `--smoke`, and single-run `--cold-start` mode
- `Fuzzy/` - baseline and optimized matcher implementations
- `Benchmarks/FuzzyMatcherBenchmarks.cs` - BenchmarkDotNet suite
- `Benchmarks/ColdStartBenchmarks.cs` - process cold-start benchmark (JIT vs NativeAOT)
- `Data/commands.txt` - source command corpus
- `IMPLEMENTATION.md` - detailed algorithm/data-layout/optimization guide

## Requirements

- .NET SDK 10 (`net10.0`)

## How to run

From the project directory:

```bash
cd AsciiFuzzyBench
```

### 1) Build

```bash
dotnet build -c Release
```

### 2) Quick smoke test

Runs one query and prints top matches:

```bash
dotnet run -c Release -- --smoke
```

### 3) Run all benchmarks

```bash
dotnet run -c Release -- --filter *
```

### 4) Run a subset (optional)

Only optimized benchmark methods:

```bash
dotnet run -c Release -- --filter *OptimizedTop1Score*
```

### 5) Run only cold-start benchmarks

```bash
dotnet run -c Release -- --filter *ColdStartBenchmarks*
```

This benchmark publishes two binaries in setup and then measures per-invocation process startup + first-query execution:

- JIT (`dotnet AsciiFuzzyBench.dll`)
- NativeAOT (`AsciiFuzzyBench` native executable)

### 6) Manual single cold-start invocation (optional)

Run one query once and print only top score (used by the cold-start benchmark harness):

```bash
dotnet run -c Release -- --cold-start optimized "webpu grp gr"
```

## Regenerating `CommandCorpus.generated.cs`

If you update `Data/commands.txt`, regenerate the static corpus source with:

```bash
dotnet run --project Tools/CorpusGen/CorpusGen.csproj -- Data/commands.txt Fuzzy/CommandCorpus.generated.cs
```

Then rebuild (and optionally re-run benchmarks):

```bash
dotnet build -c Release
```

The generator validates the input and fails if it finds unsupported characters. Current supported command characters are `a-z`, `-`, `2`, `3`, and spaces.

## Benchmark outputs

BenchmarkDotNet writes reports to:

`BenchmarkDotNet.Artifacts/results/`

Key files:

- `AsciiFuzzyBench.Benchmarks.FuzzyMatcherBenchmarks-report-github.md`
- `AsciiFuzzyBench.Benchmarks.FuzzyMatcherBenchmarks-report.csv`
- `AsciiFuzzyBench.Benchmarks.FuzzyMatcherBenchmarks-report.html`
- `AsciiFuzzyBench.Benchmarks.ColdStartBenchmarks-report.csv`
- `AsciiFuzzyBench.Benchmarks.ColdStartBenchmarks-report.html`

## Current snapshot

From the latest runs on this machine:

- Throughput benchmark (`FuzzyMatcherBenchmarks`):
  - optimized matcher is ~`60x` faster than baseline on JIT
  - optimized matcher is ~`72x` faster than baseline on NativeAOT
  - cursor variant (deriving token starts from `CommandTokenCounts`) is slower than table lookups:
    - ~`1.19x` slower than `OptimizedTop1Score` on JIT (average across 9 queries)
    - ~`1.39x` slower than `OptimizedTop1Score` on NativeAOT (average across 9 queries)
  - optimized path allocates `0 B/op`
- Cold-start benchmark (`ColdStartBenchmarks`, optimized path only):
  - JIT average: `29.99 ms`
  - NativeAOT average: `14.94 ms`
  - NativeAOT cold start is about `2.0x` faster for first-query execution
