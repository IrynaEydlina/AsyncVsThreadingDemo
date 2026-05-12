namespace AsyncVsThreadingDemo.Demos;

// SemaphoreSlim - единственный из стандартных примитивов, у которого есть WaitAsync.
// Поэтому это "правильный замок" для async-кода.
//
// Применения:
//   - Ограничить число одновременных запросов к API/БД.
//   - Сделать "async-lock" (создаём с initialCount=1, maxCount=1).
internal static class Demo12_SemaphoreSlim
{
    public static async Task RunAsync()
    {
        // Разрешаем одновременно только 3 операции из 10.
        using var semaphore = new SemaphoreSlim(initialCount: 3, maxCount: 3);

        var tasks = Enumerable.Range(1, 10).Select(async index =>
        {
            ThreadInfo.Log($"  task {index}: ожидает разрешения...");
            await semaphore.WaitAsync(); // НЕ блокирует поток, ждёт асинхронно
            try
            {
                ThreadInfo.Log($"  task {index}: ВОШЁЛ. Работает...");
                await Task.Delay(400);
                ThreadInfo.Log($"  task {index}: вышел.");
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(tasks);

        Console.WriteLine();
        Console.WriteLine("Заметь, Макс: в любой момент 'внутри' было максимум 3 задачи. Это и есть rate limiter.");
        Console.WriteLine("В мобилке полезно: например, ограничить одновременную загрузку аватарок до 4 штук,");
        Console.WriteLine("чтобы Wi-Fi бабушки в кафе не лёг под напором ScrollView с 200 пользователями.");
        Console.WriteLine();
        Console.WriteLine("Идиома 'async-lock':");
        Console.WriteLine("    private static readonly SemaphoreSlim _gate = new(1, 1);");
        Console.WriteLine("    await _gate.WaitAsync(ct);");
        Console.WriteLine("    try { /* критическая секция с await */ } finally { _gate.Release(); }");
    }
}
