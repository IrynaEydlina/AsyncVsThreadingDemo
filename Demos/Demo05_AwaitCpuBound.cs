namespace AsyncVsThreadingDemo.Demos;

// CPU-bound: считать что-то тяжёлое. Тут async сам по себе не помогает -
// нужна РЕАЛЬНАЯ параллельность (поток из пула через Task.Run).
// Поэтому правило: async для IO, Task.Run для CPU.
internal static class Demo05_AwaitCpuBound
{
    public static async Task RunAsync()
    {
        ThreadInfo.Log("Запускаем 4 CPU-задачи через Task.Run.");

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        var tasks = Enumerable.Range(1, 4).Select(index =>
            Task.Run(() =>
            {
                ThreadInfo.Log($"  CPU task #{index}: считаю на этом потоке...");
                var result = HeavyComputation();
                ThreadInfo.Log($"  CPU task #{index}: посчитал {result}");
                return result;
            })
        );

        var results = await Task.WhenAll(tasks);
        stopwatch.Stop();

        Console.WriteLine();
        Console.WriteLine($"4 CPU-задачи заняли {stopwatch.ElapsedMilliseconds}ms. Сумма: {results.Sum()}");
        Console.WriteLine();
        Console.WriteLine("Что важно понимать, Макс:");
        Console.WriteLine("  - Task.Run ЗАНЯЛ 4 потока пула на всё время счёта. Это уже многопоточность.");
        Console.WriteLine("  - В мобилке Task.Run - твой друг для тяжёлой обработки картинок/JSON,");
        Console.WriteLine("    чтобы UI-поток не задыхался и не показывал лаги в скролле.");
        Console.WriteLine("  - В обычной библиотеке мы НЕ оборачиваем sync-метод в Task.Run.");
        Console.WriteLine("    Это анти-паттерн с собственным названием: 'fake-async' или 'sync-over-async-over-sync'.");
        Console.WriteLine("  - На сервере Task.Run для каждого запроса - способ выстрелить себе в обе ноги одновременно.");
    }

    private static long HeavyComputation()
    {
        long acc = 0;
        for (var i = 0; i < 50_000_000; i++)
            acc += i;
        return acc;
    }
}
