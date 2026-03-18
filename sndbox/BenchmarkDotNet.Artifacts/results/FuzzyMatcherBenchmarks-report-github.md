```

BenchmarkDotNet v0.15.8, Linux Ubuntu 25.04 (Plucky Puffin)
11th Gen Intel Core i9-11900K 3.50GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 10.0.103
  [Host]    : .NET 10.0.3 (10.0.3, 10.0.326.7603), X64 RyuJIT x86-64-v4
  JIT       : .NET 10.0.3 (10.0.3, 10.0.326.7603), X64 RyuJIT x86-64-v4
  NativeAOT : .NET 10.0.3, X64 NativeAOT x86-64-v4

EnvironmentVariables=Empty  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                   | Job       | Toolchain         | Mean     | Error     | StdDev   | Allocated |
|------------------------- |---------- |------------------ |---------:|----------:|---------:|----------:|
| &#39;Full query: 4 tokens&#39;   | JIT       | Default           | 527.4 μs | 208.50 μs | 11.43 μs |         - |
| &#39;Short query: 1 token&#39;   | JIT       | Default           | 583.5 μs | 280.21 μs | 15.36 μs |         - |
| &#39;Medium query: 2 tokens&#39; | JIT       | Default           | 528.7 μs | 132.57 μs |  7.27 μs |         - |
| &#39;Long query: exact-ish&#39;  | JIT       | Default           | 617.5 μs |  28.64 μs |  1.57 μs |         - |
| &#39;Subsequence query&#39;      | JIT       | Default           | 502.7 μs | 117.12 μs |  6.42 μs |         - |
| &#39;No match query&#39;         | JIT       | Default           | 477.5 μs | 131.83 μs |  7.23 μs |         - |
| &#39;Allocating API&#39;         | JIT       | Default           | 591.3 μs |  76.31 μs |  4.18 μs |      88 B |
| &#39;Top-1 result&#39;           | JIT       | Default           | 588.5 μs |  55.55 μs |  3.05 μs |         - |
| &#39;Full query: 4 tokens&#39;   | NativeAOT | Latest ILCompiler | 524.2 μs |  47.24 μs |  2.59 μs |       1 B |
| &#39;Short query: 1 token&#39;   | NativeAOT | Latest ILCompiler | 606.7 μs | 121.94 μs |  6.68 μs |       1 B |
| &#39;Medium query: 2 tokens&#39; | NativeAOT | Latest ILCompiler | 554.2 μs |  94.91 μs |  5.20 μs |       1 B |
| &#39;Long query: exact-ish&#39;  | NativeAOT | Latest ILCompiler | 651.1 μs | 141.92 μs |  7.78 μs |       1 B |
| &#39;Subsequence query&#39;      | NativeAOT | Latest ILCompiler | 534.3 μs | 169.95 μs |  9.32 μs |       1 B |
| &#39;No match query&#39;         | NativeAOT | Latest ILCompiler | 501.1 μs | 117.96 μs |  6.47 μs |       1 B |
| &#39;Allocating API&#39;         | NativeAOT | Latest ILCompiler | 637.4 μs |  95.44 μs |  5.23 μs |      89 B |
| &#39;Top-1 result&#39;           | NativeAOT | Latest ILCompiler | 638.1 μs | 252.07 μs | 13.82 μs |       1 B |
