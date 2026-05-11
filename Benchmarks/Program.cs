using BenchmarkDotNet.Running;
using Benchmarks.Benchmarks; 

// Запускаем движок бенчмарков для нашего класса
BenchmarkRunner.Run<CollectionBenchmark>();
