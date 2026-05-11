using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

// Для задачи 3
builder.Services.AddMemoryCache();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();


var app = builder.Build();

// Прогрев кеша
using (var scope = app.Services.CreateScope())
{
    var cache = scope.ServiceProvider.GetRequiredService<IMemoryCache>();
    Console.WriteLine("🔥 Прогрев кэша: ключ={0}, значение={1}", "heavy_computation_result", "pre-warmed");
    
    cache.Set("heavy_computation_result", "pre-warmed", TimeSpan.FromSeconds(60));
    
    // Проверка сразу после установки
    if (cache.TryGetValue("heavy_computation_result", out string? testValue))
        Console.WriteLine("✅ Прогрев успешен, в кэше: {0}", testValue);
    else
        Console.WriteLine("❌ Прогрев НЕ удался, ключ не найден!");
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

app.Run();
