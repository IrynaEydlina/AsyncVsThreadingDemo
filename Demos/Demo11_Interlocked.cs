namespace AsyncVsThreadingDemo.Demos;

// Когда защищаем ОДНУ переменную и операция простая - Interlocked быстрее любого lock.
// Это атомарные CPU-инструкции (CAS, XADD и т.п.), без переключения в kernel mode.
//
// Что умеет Interlocked:
//   - Increment / Decrement / Add
//   - Exchange (атомарная замена)
//   - CompareExchange (атомарный CAS - основа lock-free алгоритмов)
//   - Read (атомарное чтение 64-битного значения на 32-битных платформах)
internal static class Demo11_Interlocked
{
    public static async Task RunAsync()
    {
        var counter = 0;

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < 1_000_000; i++)
                Interlocked.Increment(ref counter); // атомарно
        })));

        Console.WriteLine($"Interlocked.Increment: counter = {counter:N0}");
        Console.WriteLine();

        // CompareExchange - реализуем "максимум" lock-free
        var max = 0;
        await Task.WhenAll(Enumerable.Range(1, 1000).Select(value => Task.Run(() =>
        {
            int original;
            do
            {
                original = max;
                if (value <= original) return; // и так больше - выходим
            }
            while (Interlocked.CompareExchange(ref max, value, original) != original);
        })));

        Console.WriteLine($"Interlocked.CompareExchange: max = {max} (ожидаемо 1000)");
        Console.WriteLine();
        Console.WriteLine("Когда выбирать Interlocked:");
        Console.WriteLine("  - Счётчики, флаги, lock-free структуры.");
        Console.WriteLine("  - Любой атомарный 'прочитал-изменил-записал' через CompareExchange.");
        Console.WriteLine("  - Когда защита целой группы операций - это уже lock, не Interlocked.");
    }
}
