```

BenchmarkDotNet v0.15.8, Linux Ubuntu 25.04 (Plucky Puffin)
11th Gen Intel Core i9-11900K 3.50GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 10.0.103
  [Host]    : .NET 10.0.3 (10.0.3, 10.0.326.7603), X64 RyuJIT x86-64-v4
  JIT       : .NET 10.0.3 (10.0.3, 10.0.326.7603), X64 RyuJIT x86-64-v4
  NativeAOT : .NET 10.0.3, X64 NativeAOT x86-64-v4

IterationCount=3  LaunchCount=1  WarmupCount=3  

```
| Method                   | Job       | Runtime        | Query                | Mean      | Error     | StdDev    | Allocated |
|------------------------- |---------- |--------------- |--------------------- |----------:|----------:|----------:|----------:|
| OptimizedTop1Score       | JIT       | .NET 10.0      | cosmo(...)reate [30] |  6.664 μs | 7.6707 μs | 0.4205 μs |         - |
| OptimizedTop1Score       | NativeAOT | NativeAOT 10.0 | cosmo(...)reate [30] |  6.788 μs | 2.9442 μs | 0.1614 μs |         - |
| OptimizedTop1Score       | JIT       | .NET 10.0      | dns zone a rec add   |  7.044 μs | 1.4115 μs | 0.0774 μs |         - |
| OptimizedTop1Score       | NativeAOT | NativeAOT 10.0 | dns zone a rec add   |  7.424 μs | 1.7147 μs | 0.0940 μs |         - |
| CursorOptimizedTop1Score | JIT       | .NET 10.0      | dns zone a rec add   |  8.154 μs | 3.8668 μs | 0.2120 μs |         - |
| CursorOptimizedTop1Score | JIT       | .NET 10.0      | cosmo(...)reate [30] |  8.186 μs | 6.1986 μs | 0.3398 μs |         - |
| OptimizedTop1Score       | JIT       | .NET 10.0      | dataf(...)reate [27] |  8.514 μs | 2.2464 μs | 0.1231 μs |         - |
| OptimizedTop1Score       | JIT       | .NET 10.0      | keyvault sec set     |  9.475 μs | 7.1691 μs | 0.3930 μs |         - |
| OptimizedTop1Score       | NativeAOT | NativeAOT 10.0 | dataf(...)reate [27] |  9.507 μs | 1.9460 μs | 0.1067 μs |         - |
| OptimizedTop1Score       | JIT       | .NET 10.0      | netwo(...)reate [27] |  9.814 μs | 1.5860 μs | 0.0869 μs |         - |
| OptimizedTop1Score       | JIT       | .NET 10.0      | webpu grp gr         |  9.905 μs | 0.8992 μs | 0.0493 μs |         - |
| OptimizedTop1Score       | NativeAOT | NativeAOT 10.0 | keyvault sec set     | 10.556 μs | 2.0475 μs | 0.1122 μs |         - |
| CursorOptimizedTop1Score | JIT       | .NET 10.0      | keyvault sec set     | 10.708 μs | 2.3081 μs | 0.1265 μs |         - |
| CursorOptimizedTop1Score | NativeAOT | NativeAOT 10.0 | cosmo(...)reate [30] | 10.987 μs | 9.5895 μs | 0.5256 μs |         - |
| CursorOptimizedTop1Score | JIT       | .NET 10.0      | dataf(...)reate [27] | 11.029 μs | 2.0162 μs | 0.1105 μs |         - |
| CursorOptimizedTop1Score | NativeAOT | NativeAOT 10.0 | dns zone a rec add   | 11.244 μs | 2.1748 μs | 0.1192 μs |         - |
| OptimizedTop1Score       | NativeAOT | NativeAOT 10.0 | webpu grp gr         | 11.245 μs | 2.2926 μs | 0.1257 μs |         - |
| OptimizedTop1Score       | JIT       | .NET 10.0      | eventgrid topic list | 11.263 μs | 1.5741 μs | 0.0863 μs |         - |
| OptimizedTop1Score       | JIT       | .NET 10.0      | compute vmss update  | 11.286 μs | 8.5419 μs | 0.4682 μs |         - |
| CursorOptimizedTop1Score | JIT       | .NET 10.0      | netwo(...)reate [27] | 11.376 μs | 4.0063 μs | 0.2196 μs |         - |
| OptimizedTop1Score       | NativeAOT | NativeAOT 10.0 | netwo(...)reate [27] | 11.739 μs | 1.0804 μs | 0.0592 μs |         - |
| CursorOptimizedTop1Score | JIT       | .NET 10.0      | webpu grp gr         | 12.470 μs | 4.3596 μs | 0.2390 μs |         - |
| CursorOptimizedTop1Score | JIT       | .NET 10.0      | eventgrid topic list | 12.797 μs | 1.9571 μs | 0.1073 μs |         - |
| CursorOptimizedTop1Score | JIT       | .NET 10.0      | compute vmss update  | 13.120 μs | 3.4299 μs | 0.1880 μs |         - |
| OptimizedTop1Score       | NativeAOT | NativeAOT 10.0 | eventgrid topic list | 13.428 μs | 5.0087 μs | 0.2745 μs |         - |
| OptimizedTop1Score       | NativeAOT | NativeAOT 10.0 | compute vmss update  | 13.491 μs | 5.0101 μs | 0.2746 μs |         - |
| CursorOptimizedTop1Score | NativeAOT | NativeAOT 10.0 | dataf(...)reate [27] | 13.504 μs | 2.3579 μs | 0.1292 μs |         - |
| CursorOptimizedTop1Score | NativeAOT | NativeAOT 10.0 | keyvault sec set     | 14.144 μs | 2.7762 μs | 0.1522 μs |         - |
| CursorOptimizedTop1Score | NativeAOT | NativeAOT 10.0 | netwo(...)reate [27] | 15.258 μs | 2.1956 μs | 0.1203 μs |         - |
| CursorOptimizedTop1Score | NativeAOT | NativeAOT 10.0 | eventgrid topic list | 17.473 μs | 2.7198 μs | 0.1491 μs |         - |
| CursorOptimizedTop1Score | NativeAOT | NativeAOT 10.0 | compute vmss update  | 17.728 μs | 8.6886 μs | 0.4763 μs |         - |
| CursorOptimizedTop1Score | NativeAOT | NativeAOT 10.0 | webpu grp gr         | 18.222 μs | 5.3970 μs | 0.2958 μs |         - |
| OptimizedTop1Score       | JIT       | .NET 10.0      | stor acc show        | 22.526 μs | 6.4567 μs | 0.3539 μs |         - |
| CursorOptimizedTop1Score | JIT       | .NET 10.0      | stor acc show        | 26.228 μs | 5.3200 μs | 0.2916 μs |         - |
| OptimizedTop1Score       | NativeAOT | NativeAOT 10.0 | stor acc show        | 34.369 μs | 8.4688 μs | 0.4642 μs |         - |
| CursorOptimizedTop1Score | NativeAOT | NativeAOT 10.0 | stor acc show        | 36.960 μs | 8.0259 μs | 0.4399 μs |         - |
