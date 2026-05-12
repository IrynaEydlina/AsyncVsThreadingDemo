namespace AsyncVsThreadingDemo.Demos;

// CancellationToken - стандартный способ остановить асинхронную работу.
// Макс, для тебя это самая знакомая концепция из всех. В Dart у тебя в dio есть
// CancelToken - идея ровно та же. В http (стандартном пакете) есть Client.close().
// Любой UI-фреймворк рано или поздно даёт инструмент отменить запрос; .NET даёт его
// прямо в стандартной библиотеке через CancellationToken/CancellationTokenSource.
//
// Юзер ушёл с экрана / свайпнул назад / набрал новый поиск - старые HTTP-запросы
// и фоновую работу надо отменить, иначе:
//   - бьётся UI (старый ответ перетирает новый, юзер видит позавчерашние данные);
//   - греется батарея (привет, отзыв "приложение жрёт телефон");
//   - тратится трафик (привет, отзыв "приложение жрёт мегабайты").
//
// Три типичных паттерна:
//   1. Явный CancellationTokenSource (пользователь отменил).
//   2. CancelAfter(timeout) - таймаут.
//   3. CreateLinkedTokenSource(...) - комбинируем оба и/или внешний токен.
internal static class Demo17_CancellationToken
{
    public static async Task RunAsync()
    {
        await ExplicitCancel();
        Console.WriteLine();
        await TimeoutCancel();
        Console.WriteLine();
        await LinkedCancel();
        Console.WriteLine();
        await CooperativeWork();

        Console.WriteLine();
        Console.WriteLine("Правила хорошего тона, Максик:");
        Console.WriteLine("  - КАЖДЫЙ async-метод принимает CancellationToken последним параметром. КАЖДЫЙ.");
        Console.WriteLine("    Даже если сейчас 'нечего отменять' - через полгода будет, а сигнатуру уже не поменяешь.");
        Console.WriteLine("  - Внутри передавай его дальше: HttpClient, EF Core, Task.Delay - все умеют.");
        Console.WriteLine("  - Долгие циклы вручную: ct.ThrowIfCancellationRequested() в начале итерации.");
        Console.WriteLine("  - Лови OperationCanceledException там, где у пользователя есть последствия.");
        Console.WriteLine("    И НЕ логируй её как Error - это штатная ситуация, а не баг.");
    }

    // 1) Юзер тапнул "Отмена" - закрываем CTS.
    private static async Task ExplicitCancel()
    {
        Console.WriteLine("A) Явная отмена. Симулируем 'пользователь закрыл экран через 200ms':");

        using var cts = new CancellationTokenSource();
        _ = Task.Run(async () =>
        {
            await Task.Delay(200);
            Console.WriteLine("   [UI] юзер ушёл → cts.Cancel()");
            cts.Cancel();
        });

        try
        {
            await FakeApiCall(durationMs: 2000, cts.Token);
            Console.WriteLine("   API: ответ получен (не должны сюда дойти)");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("   API: вызов отменён, ловим OperationCanceledException - это норма.");
        }
    }

    // 2) Таймаут на запрос. Если API не ответил за N - отменяем.
    private static async Task TimeoutCancel()
    {
        Console.WriteLine("B) Таймаут запроса 300ms:");

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        try
        {
            await FakeApiCall(durationMs: 1500, cts.Token);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("   API не уложился в 300ms → отмена по таймауту.");
        }
    }

    // 3) Linked: и внешний токен (от страницы), и таймаут - кто первым сработал.
    private static async Task LinkedCancel()
    {
        Console.WriteLine("C) Linked: внешний токен страницы + локальный таймаут:");

        using var pageCts = new CancellationTokenSource();
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(pageCts.Token);
        linkedCts.CancelAfter(TimeSpan.FromMilliseconds(500));

        _ = Task.Run(async () =>
        {
            await Task.Delay(150);
            Console.WriteLine("   [UI] пользователь свайпнул назад → pageCts.Cancel()");
            pageCts.Cancel();
        });

        try
        {
            await FakeApiCall(durationMs: 2000, linkedCts.Token);
        }
        catch (OperationCanceledException)
        {
            var reason = pageCts.IsCancellationRequested ? "страница ушла" : "сработал таймаут";
            Console.WriteLine($"   Отмена: причина - {reason}.");
        }
    }

    // 4) Кооперативная отмена: свой цикл проверяет токен.
    private static async Task CooperativeWork()
    {
        Console.WriteLine("D) Кооперативная отмена внутри собственного цикла:");

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(250);

        try
        {
            await Task.Run(() =>
            {
                for (var i = 0; i < 1_000_000; i++)
                {
                    cts.Token.ThrowIfCancellationRequested();
                    if (i % 100_000 == 0)
                        ThreadInfo.Log($"  работаю, шаг {i}");
                    Thread.SpinWait(50_000);
                }
            }, cts.Token);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("   Цикл сам остановился, увидев ct.IsCancellationRequested.");
        }
    }

    // Имитация HTTP-запроса. В реальной мобилке тут был бы HttpClient.GetAsync(url, ct).
    private static async Task FakeApiCall(int durationMs, CancellationToken cancellationToken)
    {
        ThreadInfo.Log($"  [API] начали, ждём {durationMs}ms");
        await Task.Delay(durationMs, cancellationToken);
        ThreadInfo.Log("  [API] ответ готов");
    }
}
