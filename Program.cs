using AsyncVsThreadingDemo.Demos;

// Привет, Макс! Это твой персональный курс по async/threading на .NET.
// Запусти `dotnet run`, выбирай номер, читай комментарии и смотри ID потоков.
// (не бросай в меня камни, я не знаю Dart, я погуглила)
//   Dart                      .NET
//   ---------------------     -----------------------
//   Future<T>                 Task<T>
//   Future, void              Task / ValueTask
//   async/await               async/await
//   main isolate event loop   SynchronizationContext (UI-потока)
//   Isolate.spawn             new Thread / Task.Run
//   compute(...)              Task.Run на пуле
//   StreamSubscription        IAsyncEnumerable<T> / IObservable<T>
//   CancelToken (dio)         CancellationToken
//   Zone                      AsyncLocal<T>
//
// Главное отличие, которое определяет ВСЁ остальное:
//   - В Dart изоляты НЕ ШАРЯТ память. Между ними только сообщения. Поэтому в Dart-мире
//     слов "race condition", "lock", "Interlocked" почти нет - просто нечему гоняться.
//   - В .NET потоки шарят всю память приложения. Отсюда вторая половина этого курса:
//     механизмы синхронизации. Это нужно тебе, чтобы понимать, КАК наш бэк защищается
//     от гонок, и почему иногда API отвечает странно (намёк: где-то забыли lock (или не дай бог добавили lock в асинхронный код)).

var demos = new (string Title, Func<Task> Run)[]
{
    ("Sync код: один поток, всё блокируется",                Demo01_SyncBlocking.RunAsync),
    ("Thread vs Task.Run: где создаётся поток",              Demo02_ThreadVsTaskRun.RunAsync),
    ("async без await на Task.Run - НИКАКОГО нового потока", Demo03_AsyncIsNotThread.RunAsync),
    ("await Task.Delay (IO-bound): поток освобождается",     Demo04_AwaitIoBound.RunAsync),
    ("await Task.Run (CPU-bound): поток из пула",            Demo05_AwaitCpuBound.RunAsync),
    ("SynchronizationContext: куда возвращается await",      Demo06_SyncContext.RunAsync),
    ("ConfigureAwait(false): зачем нужен (и когда нет)",     Demo07_ConfigureAwait.RunAsync),
    ("Параллелизм: Task.WhenAll vs Parallel.For",            Demo08_ParallelVsWhenAll.RunAsync),
    ("Race condition без синхронизации",                     Demo09_RaceCondition.RunAsync),
    ("lock / Monitor: защита критической секции",            Demo10_LockMonitor.RunAsync),
    ("Interlocked: атомарные операции без блокировок",       Demo11_Interlocked.RunAsync),
    ("SemaphoreSlim: async-friendly ограничитель",           Demo12_SemaphoreSlim.RunAsync),
    ("ReaderWriterLockSlim: много читателей, один писатель", Demo13_ReaderWriterLock.RunAsync),
    ("ManualResetEventSlim / AutoResetEvent: сигналы",       Demo14_ResetEvents.RunAsync),
    ("Channel<T>: producer/consumer без блокировок",         Demo15_Channels.RunAsync),
    ("ThreadLocal<T> vs AsyncLocal<T> (CorrelationId)",      Demo16_ThreadLocalVsAsyncLocal.RunAsync),
    ("CancellationToken: отмена, таймаут, linked (мобилка)", Demo17_CancellationToken.RunAsync),
    ("UI-дедлок на .Result (Xamarin/MAUI/WPF)",              Demo18_UiDeadlock.RunAsync),
};

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== Async vs Threading: курс для Макса ===");
    Console.WriteLine($"Главный поток (тот, на котором ты читаешь меню): #{Environment.CurrentManagedThreadId}");
    Console.WriteLine();

    for (var index = 0; index < demos.Length; index++)
        Console.WriteLine($"  {index + 1,2}. {demos[index].Title}");

    Console.WriteLine("   0. Выход (но ты же не сдашься на полпути, Максик?)");
    Console.Write("\nМакс, выбирай: ");

    var input = Console.ReadLine();
    if (!int.TryParse(input, out var choice))
        continue;

    if (choice == 0) break;
    if (choice < 1 || choice > demos.Length) continue;

    Console.WriteLine();
    Console.WriteLine($"--- {demos[choice - 1].Title} ---");
    Console.WriteLine();

    try
    {
        await demos[choice - 1].Run();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Демка кинула исключение]: {ex.Message}");
    }

    Console.WriteLine();
    Console.WriteLine("Макс, нажми Enter - и обратно в меню.");
    Console.ReadLine();
}
