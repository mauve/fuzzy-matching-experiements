```

BenchmarkDotNet v0.15.8, Linux Ubuntu 25.04 (Plucky Puffin)
11th Gen Intel Core i9-11900K 3.50GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 10.0.103
  [Host]  : .NET 10.0.3 (10.0.3, 10.0.326.7603), X64 RyuJIT x86-64-v4
  Default : .NET 10.0.3 (10.0.3, 10.0.326.7603), X64 RyuJIT x86-64-v4

Job=Default  EnvironmentVariables=Empty  

```
| Method     | Categories   | Mean     | Error    | StdDev   | Ratio | Allocated | Alloc Ratio |
|----------- |------------- |---------:|---------:|---------:|------:|----------:|------------:|
| &#39;string[]&#39; | Full query   | 508.8 μs |  8.70 μs | 10.69 μs |  1.00 |         - |          NA |
| contiguous | Full query   | 559.9 μs |  8.10 μs |  7.58 μs |  1.10 |         - |          NA |
|            |              |          |          |          |       |           |             |
| &#39;string[]&#39; | Medium query | 523.4 μs |  9.22 μs |  8.18 μs |  1.00 |         - |          NA |
| contiguous | Medium query | 630.1 μs | 11.68 μs | 25.64 μs |  1.20 |         - |          NA |
|            |              |          |          |          |       |           |             |
| &#39;string[]&#39; | No match     | 531.6 μs | 11.72 μs | 34.39 μs |  1.00 |         - |          NA |
| contiguous | No match     | 526.7 μs | 10.24 μs | 13.31 μs |  0.99 |         - |          NA |
|            |              |          |          |          |       |           |             |
| &#39;string[]&#39; | Short query  | 587.8 μs | 11.22 μs | 12.47 μs |  1.00 |         - |          NA |
| contiguous | Short query  | 670.1 μs | 10.90 μs |  9.67 μs |  1.14 |         - |          NA |
