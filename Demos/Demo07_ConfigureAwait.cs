namespace AsyncVsThreadingDemo.Demos;

// ConfigureAwait(false) говорит: "после await мне НЕ нужно возвращаться в исходный SyncContext".
//
// Зачем нужно:
//   - В UI/WinForms/WPF (или старый ASP.NET): без false continuation идёт обратно в UI-поток,
//     это может привести к dead-lock при .Result/.Wait() и просто к лишней очереди.
//   - В библиотеках - это правило хорошего тона: ты не знаешь, кто тебя вызовет.
//
// Когда не нужно:
//   - В ASP.NET Core/Console/Worker - SyncContext отсутствует, ConfigureAwait(false) уже подразумевается.
//   - В прикладном коде, который точно работает в этой среде.
internal static class Demo07_ConfigureAwait
{
    public static async Task RunAsync()
    {
        // Сначала покажем "опасную" среду: эмулируем UI-контекст
        using var uiContext = new SingleThreadContext();
        SynchronizationContext.SetSynchronizationContext(uiContext);

        Console.WriteLine("С ConfigureAwait(true) (по умолчанию) - continuation вернётся в UI-петлю:");
        await uiContext.RunAsync(async () =>
        {
            ThreadInfo.Log("  до await");
            await Task.Delay(150); // == ConfigureAwait(true)
            ThreadInfo.Log("  после await - мы СНОВА в UI-потоке");
        });

        Console.WriteLine();
        Console.WriteLine("С ConfigureAwait(false) - continuation на пуле, в UI не возвращаемся:");
        await uiContext.RunAsync(async () =>
        {
            ThreadInfo.Log("  до await");
            await Task.Delay(150).ConfigureAwait(false);
            ThreadInfo.Log("  после await - поток ИЗ ПУЛА, не UI");
        });

        SynchronizationContext.SetSynchronizationContext(null);

        Console.WriteLine();
        Console.WriteLine("Правило, Макс:");
        Console.WriteLine("  - В Dart аналога ConfigureAwait НЕТ. Тебя это лично не касается на стороне мобилки.");
        Console.WriteLine("  - НО: если ты лезешь читать наш код или ревьюишь .NET-библиотеку - увидишь");
        Console.WriteLine("    ConfigureAwait(false) на каждом await. Это не паранойя, это правило хорошего тона (на которое мы положили болт).");
        Console.WriteLine("  - Если когда-нибудь будешь писать .NET-клиент (Console/CLI к нашему API) - тоже не надо.");
        Console.WriteLine("    Console и ASP.NET Core контекста не имеют, поведение и так такое, как хочется.");
        Console.WriteLine("  - В ASP.NET Core / Console / Worker → пофиг (но в библиотеках всё равно ставь).");
    }

    private sealed class SingleThreadContext : SynchronizationContext, IDisposable
    {
        private readonly System.Collections.Concurrent.BlockingCollection<(SendOrPostCallback, object?)> _queue = new();
        private readonly Thread _loop;

        public SingleThreadContext()
        {
            _loop = new Thread(() =>
            {
                SetSynchronizationContext(this);
                foreach (var (callback, state) in _queue.GetConsumingEnumerable())
                    callback(state);
            }) { IsBackground = true, Name = "ui-loop" };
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

        public void Dispose() => _queue.CompleteAdding();
    }
}
