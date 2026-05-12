using System.Collections.Concurrent;

namespace AsyncVsThreadingDemo.Demos;

// КЛАССИЧЕСКИЙ ДЕДЛОК .Result / .Wait() В UI-КОНТЕКСТЕ.
//
// Макс, отдельная пометка для тебя: в Dart этот баг ВЫЗВАТЬ НЕЛЬЗЯ.
// В Dart нет .Result/.Wait() - синхронно вытащить значение из Future невозможно
// языковым средствами. Это сознательное решение дизайнеров языка: они учли наш
// .NET-овский опыт и закрыли этот класс багов на уровне синтаксиса.
//
// Зачем тогда тебе эта демка? Чтобы:
//   1) понимать, почему наш .NET-бэк выглядит так, как выглядит;
//   2) если когда-то будешь писать .NET-код против нашего API (CLI/Console/тесты) - знал, куда не наступать;
//
// Сценарий в .NET (Xamarin / MAUI / WPF / WinForms / старый ASP.NET):
//   var data = MyApiClient.GetUserAsync().Result;   // ← дедлок, приложение висит навсегда
//
// Что происходит:
//   1) UI-поток вызывает GetUserAsync(), доходит до await HttpClient.GetAsync(...).
//   2) UI-поток ЗАХВАТЫВАЕТ сам себя через .Result и стоит, ждёт Task.
//   3) HTTP-запрос завершается на потоке пула.
//   4) Continuation хочет вернуться в UI-контекст (await по умолчанию = ConfigureAwait(true)).
//   5) Но UI-поток занят - он же сам ждёт через .Result. Никто никого никогда не пускает.
//   6) Приложение фризится навсегда.
//
// В этой демке мы воспроизводим это БЕЗ настоящего UI, через свой однопоточный SyncContext.
internal static class Demo18_UiDeadlock
{
    public static async Task RunAsync()
    {
        Console.WriteLine("Эмулируем UI-поток (один поток + очередь, как в Xamarin/MAUI/WPF).\n");

        using var uiContext = new SingleThreadContext();

        Console.WriteLine("Часть 1: ПЛОХО - .Result на UI-потоке. Поставим таймаут 2 сек, чтобы не висеть вечно.\n");
        var deadlocked = await uiContext.TryRunAsync(BadCallerUsingResult, timeout: TimeSpan.FromSeconds(2));
        Console.WriteLine(deadlocked
            ? "   → Поймали дедлок. UI повис, .Result так и не вернулся за 2 секунды."
            : "   → Странно, дедлока не было (значит SyncContext не как у UI).");

        Console.WriteLine();
        Console.WriteLine("Часть 2: ХОРОШО - await вместо .Result.\n");
        await uiContext.RunAsync(GoodCallerUsingAwait);

        Console.WriteLine();
        Console.WriteLine("Часть 3: ХОРОШО - .Result, но в БИБЛИОТЕКЕ стоял ConfigureAwait(false).\n");
        await uiContext.RunAsync(CallerWithConfigureAwaitFalseInside);

        Console.WriteLine();
        Console.WriteLine("Заповеди (Макс, это не про Dart, это про .NET-мир):");
        Console.WriteLine("  1) НИКОГДА не делай .Result / .Wait() / GetAwaiter().GetResult() на UI-потоке.");
        Console.WriteLine("     НИКОГДА. НИКОГДА. Даже 'на один разочек, ну быстренько'. Особенно так.");
        Console.WriteLine("  2) Async-цепочка должна быть async до самого верха (event handler в UI).");
        Console.WriteLine("     Это называется 'async all the way'. В Dart это, кстати, единственный способ.");
        Console.WriteLine("  3) В .NET-библиотеке ставь ConfigureAwait(false) на КАЖДЫЙ await.");
        Console.WriteLine("     Это защита от чужих .Result в коде потребителей.");
        Console.WriteLine("  4) Дедлок исчезает в ASP.NET Core (там нет SyncContext). Поэтому фраза");
        Console.WriteLine("     'у нас на бэке работает' НИЧЕГО не значит для UI-приложения на .NET.");
        Console.WriteLine();
        Console.WriteLine("Главный вынос лично для тебя, Макс:");
        Console.WriteLine("  Когда тебе в SDK или примере к API увидится `.ConfigureAwait(false)` -");
        Console.WriteLine("  ты теперь знаешь, ЗАЧЕМ оно там. Не магия, не стиль, а защита от вот этого дедлока.");
        Console.WriteLine("  спойлер: у нас нет практически нет .ConfigureAwait(false)");
    }

    // ПЛОХОЙ обработчик кнопки: смешивает sync и async через .Result.
    private static void BadCallerUsingResult()
    {
        ThreadInfo.Log("  [UI] клик кнопки → вызываем .Result");
        var result = FakeApiCallAsync().Result; // ← дедлок
        ThreadInfo.Log($"  [UI] получили '{result}' (мы сюда не дойдём)");
    }

    private static async Task GoodCallerUsingAwait()
    {
        ThreadInfo.Log("  [UI] клик кнопки → await FakeApiCallAsync()");
        var result = await FakeApiCallAsync();
        ThreadInfo.Log($"  [UI] получили '{result}' - без дедлока. Мы снова в UI-потоке.");
    }

    private static Task CallerWithConfigureAwaitFalseInside()
    {
        ThreadInfo.Log("  [UI] клик кнопки → .Result, но библиотека внутри сделала ConfigureAwait(false)");
        var result = FakeApiCallAsync_LibraryStyle().Result; // в реальной жизни тоже не делай так
        ThreadInfo.Log($"  [UI] получили '{result}' - дедлока нет, потому что continuation не просился в UI.");
        return Task.CompletedTask;
    }

    // "API call" в стиле прикладного кода (default = ConfigureAwait(true) → хочет вернуться в UI).
    private static async Task<string> FakeApiCallAsync()
    {
        ThreadInfo.Log("    [API] начали, идём в пул через await");
        await Task.Delay(200); // continuation хочет вернуться в UI
        ThreadInfo.Log("    [API] хотим вернуться в UI-поток... (если он занят .Result - дедлок)");
        return "user data";
    }

    // "API call" в стиле БИБЛИОТЕКИ (ConfigureAwait(false) на каждом await).
    private static async Task<string> FakeApiCallAsync_LibraryStyle()
    {
        ThreadInfo.Log("    [API-lib] начали");
        await Task.Delay(200).ConfigureAwait(false);
        ThreadInfo.Log("    [API-lib] continuation на пуле - UI не дёргаем");
        return "user data";
    }

    // Минимальный однопоточный SyncContext, симулирующий UI-петлю.
    private sealed class SingleThreadContext : SynchronizationContext, IDisposable
    {
        private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _queue = new();
        private readonly Thread _loop;

        public SingleThreadContext()
        {
            _loop = new Thread(() =>
            {
                SetSynchronizationContext(this);
                foreach (var (callback, state) in _queue.GetConsumingEnumerable())
                    callback(state);
            })
            { IsBackground = true, Name = "ui-thread" };
            _loop.Start();
        }

        public override void Post(SendOrPostCallback callback, object? state) => _queue.Add((callback, state));

        public Task RunAsync(Func<Task> work)
        {
            var tcs = new TaskCompletionSource();
            Post(async _ =>
            {
                try { await work(); tcs.SetResult(); }
                catch (Exception ex) { tcs.SetException(ex); }
            }, null);
            return tcs.Task;
        }

        public Task<bool> TryRunAsync(Action work, TimeSpan timeout)
        {
            var tcs = new TaskCompletionSource<bool>();
            Post(_ =>
            {
                try { work(); tcs.TrySetResult(false); }
                catch (Exception ex) { tcs.TrySetException(ex); }
            }, null);

            return Task.WhenAny(tcs.Task, Task.Delay(timeout))
                .ContinueWith(t => !tcs.Task.IsCompleted); // true == залип, не успел
        }

        public void Dispose() => _queue.CompleteAdding();
    }
}
