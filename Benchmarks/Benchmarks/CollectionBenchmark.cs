using BenchmarkDotNet.Attributes;

namespace Benchmarks.Benchmarks;

[MemoryDiagnoser]
public class CollectionBenchmark
{
    private const int Size = 10_000;
    private const int SearchValue = Size - 1; // Ищем последний элемент — худший кейс для List

    private List<int> _list = null!;
    private HashSet<int> _hashSet = null!;

    [GlobalSetup]
    public void Setup()
    {
        _list = Enumerable.Range(0, Size).ToList();
        _hashSet = new HashSet<int>(_list);
    }

    [Benchmark]
    public int ListSearch() => _list.FirstOrDefault(x => x == SearchValue);

    [Benchmark]
    public bool HashSetSearch() => _hashSet.Contains(SearchValue);
}
