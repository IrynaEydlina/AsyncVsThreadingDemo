using System.Collections.Concurrent;

namespace AsyncVsThreadingDemo.Demos;

// Куда возвращается await после ожидания? Зависит от SynchronizationContext.
//
//  - WinForms / WPF      : SynchronizationContext возвращает в UI-поток (всегда тот же).
//  - ASP.NET (Framework) : тот же AspNetSynchronizationContext, поток может быть другой,
//                          но контекст запроса восстановлен.
//  - ASP.NET Core / Console / Worker : контекста НЕТ. Continuation идёт
//                          на любом свободном пуловом потоке.
//
// В этой консольке мы сами ставим свой SyncContext и сравним.
internal static class Demo06_SyncContext
{
    public static async Task RunAsync()
    {
        Console.WriteLine("1) БЕЗ SynchronizationContext (как в Console / ASP.NET Core):");
        SynchronizationContext.SetSynchronizationContext(null);
        await ShowAwaitBehaviour();

        Console.WriteLine();
        Console.WriteLine("2) С SynchronizationContext, который маршалит на ОДИН поток (как WinForms/WPF):");

        using var singleThreadContext = new SingleThreadSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(singleThreadContext);

        // Стартуем работу на единственном потоке-петле
        var workTask = singleThreadContext.RunAsync(ShowAwaitBehaviour);
        await workTask;

        SynchronizationContext.SetSynchronizationContext(null);

        Console.WriteLine();
        Console.WriteLine("Вывод, Максик:");
        Console.WriteLine("  Console.App   → continuation на любом потоке пула.");
        Console.WriteLine("  WinForms/WPF  → continuation В ТОТ ЖЕ UI-поток (там, где можно трогать контролы).");
        Console.WriteLine("  ASP.NET Core  → contextless. Любой пуловый поток.");
        Console.WriteLine();
        Console.WriteLine("Аналогия для с мобилкой (Dart/Flutter):");
        Console.WriteLine("  В Dart весь UI-код крутится на main isolate с единым event loop. Когда ты делаешь");
        Console.WriteLine("  `await http.get(...)`, после await ты автоматически снова в main isolate. Это то же,");
        Console.WriteLine("  что в WPF делает SynchronizationContext - просто в Dart встроено в платформу и без");
        Console.WriteLine("  отдельного слова. В Flutter ты этого даже не замечаешь, и это правильно.");
    }

    private static async Task ShowAwaitBehaviour()
    {
        ThreadInfo.Log("  до await");
        await Task.Delay(150);
        ThreadInfo.Log("  после await #1");
        await Task.Delay(150);
        ThreadInfo.Log("  после await #2");
    }

    // Минимальный SyncContext, который имитирует UI: одна очередь, один поток-петля.
    private sealed class SingleThreadSynchronizationContext : SynchronizationContext, IDisposable
    {
        private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _queue = new();
        private readonly Thread _loopThread;

        public SingleThreadSynchronizationContext()
        {
            _loopThread = new Thread(Loop) { IsBackground = true, Name = "fake-ui-loop" };
            _loopThread.Start();
        }

        public override void Post(SendOrPostCallback callback, object? state) =>
            _queue.Add((callback, state));

        public override void Send(SendOrPostCallback callback, object? state) =>
            throw new NotSupportedException("Эта демка использует только Post.");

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

        private void Loop()
        {
            SetSynchronizationContext(this);
            foreach (var (callback, state) in _queue.GetConsumingEnumerable())
                callback(state);
        }

        public void Dispose() => _queue.CompleteAdding();
    }
}
