using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PerformanceController(
    IMemoryCache cache,
    ILogger<PerformanceController> logger) : ControllerBase
{
    // 🔴 Словарь семафоров: один семафор на ключ кэша
    // ConcurrentDictionary потокобезопасен для добавления/удаления
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> CacheLocks 
        = new();
    
    private const string CacheKey = "heavy_computation_result";
    private const int CacheDurationSeconds = 30;

    
    [HttpGet("cpu-load")]
    public IActionResult CpuLoad()
    {
        // Имитация тяжёлой вычислительной нагрузки:
        // 1 000 000 итераций вычисления хеша.
        var data = Encoding.UTF8.GetBytes("benchmark-data-" + Guid.NewGuid());
        
        for (var i = 0; i < 1_000_000; i++)
        {
            using var sha = SHA256.Create();
            data = sha.ComputeHash(data);
        }
        
        return Ok(new { processed = data.Length, timestamp = DateTime.UtcNow });
    }
    
    [HttpGet("data")]
    public async Task<IActionResult> GetData()
    {
        // 1️⃣ Пробуем достать из кэша
        if (cache.TryGetValue(CacheKey, out string? cachedResult))
        {
            logger.LogInformation("✅ Cache HIT: {CacheKey}", CacheKey);
            return Ok(new { data = cachedResult, source = "cache", timestamp = DateTime.UtcNow });
        }

        // 2️⃣ Кэш пуст → имитируем тяжёлую операцию
        logger.LogInformation("❌ Cache MISS: {CacheKey}. Запуск вычисления...", CacheKey);
        await Task.Delay(500); // 500 мс задержка

        // Генерируем "результат" (уникальный, чтобы было видно, когда он меняется)
        var result = $"payload-{Guid.NewGuid():N}";

        // 3️⃣ Кладём в кэш на CacheDurationSeconds секунд
        cache.Set(CacheKey, result, TimeSpan.FromSeconds(CacheDurationSeconds));
        logger.LogInformation("📦 Данные сохранены в кэш на {Duration}с", CacheDurationSeconds);

        return Ok(new { data = result, source = "computed", timestamp = DateTime.UtcNow });
    }
    
    // Endpoint с защитой от "Thundering Herd" через SemaphoreSlim + двойную проверку.
    [HttpGet("data-adv")]
    public async Task<IActionResult> GetDataAdv()
    {
        // 1️⃣ Пробуем быстро получить из кэша (без блокировки)
        if (cache.TryGetValue(CacheKey, out string? cachedResult))
        {
            logger.LogInformation("✅ Cache HIT: {CacheKey}", CacheKey);
            return Ok(new { data = cachedResult, source = "cache", timestamp = DateTime.UtcNow });
        }

        // 2️⃣ Кэш пуст → получаем или создаём семафор для этого ключа
        var cacheLock = CacheLocks.GetOrAdd(CacheKey, _ => new SemaphoreSlim(1, 1));
        
        // 3️⃣ Ждём входа в критическую секцию
        await cacheLock.WaitAsync();
        
        try
        {
            // 🔁 ДВОЙНАЯ ПРОВЕРКА (Double-Check Locking)
            // Пока мы ждали семафор, другой запрос мог уже заполнить кэш
            if (cache.TryGetValue(CacheKey, out cachedResult))
            {
                logger.LogInformation("✅ Cache HIT (after lock): {CacheKey}", CacheKey);
                return Ok(new { data = cachedResult, source = "cache", timestamp = DateTime.UtcNow });
            }

            // 4️⃣ Кэш всё ещё пуст → выполняем тяжёлую операцию (строго один поток!)
            logger.LogInformation("⚙️ Вычисляем значение для {CacheKey} (единственный поток)", CacheKey);
            await Task.Delay(500);
            
            var result = $"payload-{Guid.NewGuid():N}";

            // 5️⃣ Сохраняем в кэш + restart TTL. При чтении данные живут в кеше снова CacheDurationSeconds
            var options = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromSeconds(CacheDurationSeconds))
                .SetPriority(CacheItemPriority.High);
            
            cache.Set(CacheKey, result, options);
            logger.LogInformation("📦 Данные сохранены в кэш на {Duration}с", CacheDurationSeconds);

            return Ok(new { data = result, source = "computed", timestamp = DateTime.UtcNow });
        }
        finally
        {
            // 6️⃣ Обязательно освобождаем семафор!
            cacheLock.Release();
            
            // 🔹 Опционально: убираем семафор, если он больше не нужен
            // (защита от утечки памяти при большом количестве ключей)
            if (CacheLocks.TryGetValue(CacheKey, out var sem) && sem.CurrentCount == 1)
            {
                CacheLocks.TryRemove(CacheKey, out _);
            }
        }
    }
}
