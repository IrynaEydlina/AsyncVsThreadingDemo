namespace AsyncVsThreadingDemo.Demos;

// lock(obj) { ... }   ≡   Monitor.Enter(obj); try { ... } finally { Monitor.Exit(obj); }
//
// Правила:
//   - блокируй на ОТДЕЛЬНОМ private readonly object, не на this / typeof / строках.
//   - в .NET 9 появился специальный тип System.Threading.Lock (быстрее, удобнее).
//     ВАЖНО, Макс: новый Lock - это БЫСТРАЯ замена lock(object), а НЕ его async-версия.
//     Любой lock (старый и новый) thread-affine: отпустить должен тот же поток, что взял.
//     Поэтому await ВНУТРИ lock запрещён компилятором:
//       - старый lock(object) → CS1996: Cannot await in the body of a lock statement.
//       - новый lock(Lock)    → CS9217: A lock statement on a value of type
//                                       'System.Threading.Lock' cannot contain an 'await'.
//     Можно делать await ДО и ПОСЛЕ lock, нельзя - внутри. Если нужна критическая секция
//     с await внутри - бери SemaphoreSlim(1,1).WaitAsync (демка 12).
internal static class Demo10_LockMonitor
{
    public static async Task RunAsync()
    {
        await RunWithClassicLock();
        Console.WriteLine();
        await RunWithDotnet9Lock();
    }

    private static async Task RunWithClassicLock()
    {
        Console.WriteLine("A) Классический lock на object:");

        var gate = new object();
        var counter = 0;

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < 1_000_000; i++)
            {
                lock (gate)
                {
                    counter++; // критическая секция
                }
            }
        })));

        Console.WriteLine($"   counter = {counter:N0} (ожидаемо 8 000 000)");
    }

    private static async Task RunWithDotnet9Lock()
    {
        Console.WriteLine("B) Новый System.Threading.Lock из .NET 9 (тот же смысл, чуть быстрее):");

        var gate = new Lock();
        var counter = 0;

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < 1_000_000; i++)
            {
                lock (gate)
                {
                    counter++;
                }
            }
        })));

        Console.WriteLine($"   counter = {counter:N0}");
        Console.WriteLine();
        Console.WriteLine("Подводные камни lock:");
        Console.WriteLine("  - Дедлок при разном порядке захвата нескольких блокировок (см. ниже про обед).");
        Console.WriteLine("  - Долго держать lock = убить параллелизм. Внутри lock - быстро и по делу.");
        Console.WriteLine("  - В async-методе можно делать lock ДО и ПОСЛЕ await, но НЕ удерживать его через await.");
        Console.WriteLine("    Новый System.Threading.Lock тут не помогает - он быстрее, но семантически такой же.");
        Console.WriteLine("    Нужна критическая секция с await внутри → SemaphoreSlim(1,1) (демка 12).");
        Console.WriteLine();
        Console.WriteLine("Байка про дедлок: Макс берёт вилку, потом ждёт ложку. Я беру ложку, жду вилку.");
        Console.WriteLine("Обед не состоялся, оба умерли с голоду. Это и есть классический dining philosophers.");
    }
}
