namespace AsyncVsThreadingDemo.Demos;

// Базовая картина: синхронный код всегда выполняется на ОДНОМ потоке,
// тот, кто его вызвал. Thread.Sleep блокирует именно этот поток.
internal static class Demo01_SyncBlocking
{
    public static Task RunAsync()
    {
        ThreadInfo.Log("До вызова DoWork() - это поток, который запустил демку.");

        DoWork();

        ThreadInfo.Log("После DoWork() - тот же поток. Никакого параллелизма нет.");
        Console.WriteLine();
        Console.WriteLine("Вывод для Макса: sync-метод НИКОГДА не создаёт поток сам по себе.");
        Console.WriteLine("Thread.Sleep блокирует поток целиком: пока он спит, ничего другого он сделать не может.");
        Console.WriteLine("Аналогия для Dart: представь, что main isolate ушёл в while(true){} - event loop встал,");
        Console.WriteLine("кадры не рисуются, скролл колом. Тут то же самое, только для серверного потока.");

        return Task.CompletedTask;
    }

    private static void DoWork()
    {
        ThreadInfo.Log("  DoWork: начали. Сейчас будет Thread.Sleep(500) - поток заблокирован.");
        Thread.Sleep(500);
        ThreadInfo.Log("  DoWork: проснулись, тот же поток.");
    }
}
