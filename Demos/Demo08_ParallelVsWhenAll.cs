namespace AsyncVsThreadingDemo.Demos;

// Параллелизм бывает разный:
//   - Task.WhenAll(async ...)   → конкурентность для IO. Один поток может крутить много задач.
//   - Parallel.For / ForEachAsync → параллельность для CPU/смешанной работы, с ограничением потоков.
//   - PLINQ                     → декларативная параллельная LINQ-обработка.
internal static class Demo08_ParallelVsWhenAll
{
    public static async Task RunAsync()
    {
        Console.WriteLine("A) Task.WhenAll - 20 IO-операций по 300ms одновременно");
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ => await Task.Delay(300)));

        stopwatch.Stop();
        Console.WriteLine($"   Заняло {stopwatch.ElapsedMilliseconds}ms (ожидаемо ~300ms).");
        Console.WriteLine();

        Console.WriteLine("B) Parallel.ForEachAsync - те же 20, но ограничиваем степень параллелизма = 4");
        stopwatch.Restart();
        await Parallel.ForEachAsync(
            Enumerable.Range(0, 20),
            new ParallelOptions { MaxDegreeOfParallelism = 4 },
            async (item, ct) => await Task.Delay(300, ct));
        stopwatch.Stop();
        Console.WriteLine($"   Заняло {stopwatch.ElapsedMilliseconds}ms (~ 20/4 × 300 = 1500ms).");
        Console.WriteLine();

        Console.WriteLine("C) Parallel.For - CPU-нагрузка, потоки реально работают параллельно");
        stopwatch.Restart();
        long total = 0;
        Parallel.For(0, 8, _ =>
        {
            ThreadInfo.Log("  Parallel.For body");
            long acc = 0;
            for (var i = 0; i < 30_000_000; i++) acc += i;
            Interlocked.Add(ref total, acc);
        });
        stopwatch.Stop();
        Console.WriteLine($"   Сумма {total}, заняло {stopwatch.ElapsedMilliseconds}ms.");

        Console.WriteLine();
        Console.WriteLine("Когда что выбирать:");
        Console.WriteLine("  IO ×N           → Task.WhenAll или ForEachAsync (с MaxDegreeOfParallelism).");
        Console.WriteLine("  CPU loop        → Parallel.For / PLINQ.");
        Console.WriteLine("  Один тяжёлый    → Task.Run.");
        Console.WriteLine("  Pipeline        → Channel<T> (см. демку 15).");
    }
}
