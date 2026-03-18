```

BenchmarkDotNet v0.15.8, Linux Ubuntu 25.04 (Plucky Puffin)
11th Gen Intel Core i9-11900K 3.50GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 10.0.103
  [Host]    : .NET 10.0.3 (10.0.3, 10.0.326.7603), X64 RyuJIT x86-64-v4
  ColdStart : .NET 10.0.3 (10.0.3, 10.0.326.7603), X64 RyuJIT x86-64-v4

Job=ColdStart  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                      | Query               | Mean     | Error     | StdDev   | Ratio | RatioSD |
|---------------------------- |-------------------- |---------:|----------:|---------:|------:|--------:|
| NativeAotOptimizedColdStart | compute vmss update | 14.91 ms | 20.781 ms | 1.139 ms |  0.51 |    0.03 |
| JitOptimizedColdStart       | compute vmss update | 29.25 ms |  9.958 ms | 0.546 ms |  1.00 |    0.02 |
|                             |                     |          |           |          |       |         |
| NativeAotOptimizedColdStart | stor acc show       | 14.73 ms |  6.756 ms | 0.370 ms |  0.47 |    0.01 |
| JitOptimizedColdStart       | stor acc show       | 31.37 ms |  5.536 ms | 0.303 ms |  1.00 |    0.01 |
|                             |                     |          |           |          |       |         |
| NativeAotOptimizedColdStart | webpu grp gr        | 15.17 ms | 12.119 ms | 0.664 ms |  0.52 |    0.02 |
| JitOptimizedColdStart       | webpu grp gr        | 29.34 ms | 12.873 ms | 0.706 ms |  1.00 |    0.03 |
