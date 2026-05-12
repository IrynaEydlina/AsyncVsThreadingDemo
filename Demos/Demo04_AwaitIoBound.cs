namespace AsyncVsThreadingDemo.Demos;

// IO-bound: Task.Delay, HttpClient, файлы с FileOptions.Asynchronous, SQL ExecuteAsync.
// На время ожидания ПОТОК НЕ ЗАНЯТ. Это главное преимущество async для серверов:
// один поток обслуживает много запросов, пока они ждут IO.
// Пока висит ожидание - на стороне ОС работает IOCP/completion port, не наш поток.
internal static class Demo04_AwaitIoBound
{
    public static async Task RunAsync()
    {
        ThreadInfo.Log("Запускаем 10 'IO-операций' параллельно через Task.Delay.");
        ThreadInfo.Log("Заметь: потоков занято МАЛО, хотя ожиданий - 10.");

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Макс, представь: 10 параллельных запросов к нашему API. Магия в том, что
        // на бэке ASP.NET Core делает то же самое - один поток обслуживает кучу запросов,
        // пока они ждут БД. Поэтому твоя мобилка летает, а серверы у нас не плавятся.

        var tasks = Enumerable.Range(1, 10).Select(async index =>
        {
            ThreadInfo.Log($"  Task #{index}: ДО await Task.Delay");
            await Task.Delay(500); // имитация IO. Никакой поток не блокируется.
            ThreadInfo.Log($"  Task #{index}: ПОСЛЕ await - это continuation на пуле.");
        });

        await Task.WhenAll(tasks);

        stopwatch.Stop();
        Console.WriteLine();
        Console.WriteLine($"Все 10 ожиданий по 500ms заняли ~{stopwatch.ElapsedMilliseconds}ms (а не 5000ms).");
        Console.WriteLine("Это и есть async для IO: параллелизм БЕЗ кучи потоков.");
        Console.WriteLine();
        Console.WriteLine("Сравни мысленно с Thread.Sleep(500) ×10 синхронно - это или 5 секунд,");
        Console.WriteLine("или 10 заблокированных потоков по 500ms.");
    }
}
