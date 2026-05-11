```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.4946/25H2/2025Update/HudsonValley2)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 9.0.305
  [Host]     : .NET 9.0.9 (9.0.9, 9.0.925.41916), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 9.0.9 (9.0.9, 9.0.925.41916), X64 RyuJIT x86-64-v3


```
| Method        | Mean         | Error      | StdDev     | Allocated |
|-------------- |-------------:|-----------:|-----------:|----------:|
| ListSearch    | 2,096.608 ns | 26.1355 ns | 24.4471 ns |         - |
| HashSetSearch |     1.753 ns |  0.0588 ns |  0.0765 ns |         - |
