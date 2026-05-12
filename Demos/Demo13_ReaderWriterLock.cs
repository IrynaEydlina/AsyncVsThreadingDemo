namespace AsyncVsThreadingDemo.Demos;

// ReaderWriterLockSlim - когда чтений много, а записей мало.
// Несколько потоков могут читать ОДНОВРЕМЕННО; писатель - эксклюзивно.
//
// API:
//   EnterReadLock / ExitReadLock
//   EnterWriteLock / ExitWriteLock
//   EnterUpgradeableReadLock - читаешь, потом можешь повысить до Write.
//
// Для async-кода у него нет аналога WaitAsync. Если нужен async - обычно делают
// две SemaphoreSlim или используют AsyncReaderWriterLock (например, из Nito.AsyncEx).
internal static class Demo13_ReaderWriterLock
{
    public static async Task RunAsync()
    {
        using var rwLock = new ReaderWriterLockSlim();
        var data = new Dictionary<int, int>();

        // 1 писатель пишет, 6 читателей читают параллельно
        var writer = Task.Run(() =>
        {
            for (var i = 0; i < 10; i++)
            {
                rwLock.EnterWriteLock();
                try
                {
                    data[i] = i * i;
                    ThreadInfo.Log($"  WRITER: записал {i} -> {i * i} (эксклюзивно)");
                }
                finally { rwLock.ExitWriteLock(); }

                Thread.Sleep(100);
            }
        });

        var readers = Enumerable.Range(1, 6).Select(readerId => Task.Run(() =>
        {
            for (var i = 0; i < 5; i++)
            {
                rwLock.EnterReadLock();
                try
                {
                    var snapshot = data.Count;
                    ThreadInfo.Log($"  reader {readerId}: вижу {snapshot} ключей (параллельно с другими читателями)");
                }
                finally { rwLock.ExitReadLock(); }

                Thread.Sleep(50);
            }
        })).ToArray();

        await Task.WhenAll(readers.Append(writer));

        Console.WriteLine();
        Console.WriteLine("Когда брать:");
        Console.WriteLine("  - Кеш, словарь, конфиг - много читают, редко пишут.");
        Console.WriteLine("  - Если соотношение примерно 50/50 - обычный lock проще и не медленнее.");
    }
}
