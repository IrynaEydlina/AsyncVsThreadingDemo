namespace AsyncVsThreadingDemo.Demos;

// Два способа реально создать/занять поток:
//   1) new Thread(...).Start() - это РУЧНОЕ создание ОС-потока (foreground по умолчанию).
//   2) Task.Run(...) - берёт поток из ThreadPool (background, переиспользуется).
// В обоих случаях вызывающий поток не блокируется.
internal static class Demo02_ThreadVsTaskRun
{
    public static async Task RunAsync()
    {
        ThreadInfo.Log("Главный поток демки.");

        // --- new Thread ---
        var manualThread = new Thread(() =>
        {
            ThreadInfo.Log("  new Thread: тут полностью новый поток (не из пула).");
            Thread.Sleep(300);
        })
        {
            IsBackground = true,
            Name = "manual-thread"
        };
        manualThread.Start();
        manualThread.Join(); // ждём завершения

        Console.WriteLine();

        // --- Task.Run ---
        await Task.Run(() =>
        {
            ThreadInfo.Log("  Task.Run: поток ИЗ ПУЛА (IsThreadPoolThread = true).");
            Thread.Sleep(300);
        });

        Console.WriteLine();
        Console.WriteLine("Вывод, Макс:");
        Console.WriteLine("  new Thread     - дорого, отдельный ОС-поток, своя стека (~1 MB), руками управляешь.");
        Console.WriteLine("                   Если ты увидел в нашем коде `new Thread`- говори мне, уволим всех разрабов. (за редким исключением)");
        Console.WriteLine("  Task.Run       - дёшево, переиспользуется, по умолчанию background. Дефолт для CPU-работы.");
        Console.WriteLine("  Оба создают/занимают ПОТОК. Это многопоточность, а не асинхронность - записали на будущее.");
        Console.WriteLine();
        Console.WriteLine("Аналогия с Dart: Task.Run в .NET ~ compute(...) в Dart. Разница только в том,");
        Console.WriteLine("что у нас потоки шарят память (отсюда боль с гонками), а у Dart - сообщения между изолятами.");
    }
}
