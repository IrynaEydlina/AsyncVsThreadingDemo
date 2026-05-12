namespace AsyncVsThreadingDemo.Demos;

// События-сигналы. "Подожди, пока другой поток скажет - иди".
//
//   ManualResetEventSlim - Set() открывает "ворота" всем, пока не сделаешь Reset().
//   AutoResetEvent       - Set() пропускает РОВНО ОДИН поток, потом сразу закрывается.
//   CountdownEvent       - ждать, пока N сигналов не наберётся.
//   Barrier              - все потоки встречаются в точке и идут дальше синхронно.
//
// Для async-эквивалента есть TaskCompletionSource - он играет роль "ручного" сигнала.
internal static class Demo14_ResetEvents
{
    public static async Task RunAsync()
    {
        await DemoManualResetEvent();
        Console.WriteLine();
        await DemoAutoResetEvent();
        Console.WriteLine();
        await DemoTaskCompletionSource();
    }

    private static async Task DemoManualResetEvent()
    {
        Console.WriteLine("A) ManualResetEventSlim - открыли, пошли ВСЕ ждущие:");
        using var gate = new ManualResetEventSlim(initialState: false);

        var workers = Enumerable.Range(1, 4).Select(id => Task.Run(() =>
        {
            ThreadInfo.Log($"  worker {id}: жду сигнала");
            gate.Wait();
            ThreadInfo.Log($"  worker {id}: ПОШЁЛ");
        })).ToArray();

        await Task.Delay(300);
        Console.WriteLine("   ...основной поток вызывает Set() - пускаем всех");
        gate.Set();
        await Task.WhenAll(workers);
    }

    private static async Task DemoAutoResetEvent()
    {
        Console.WriteLine("B) AutoResetEvent - один Set() пропускает ровно одного:");
        var gate = new AutoResetEvent(initialState: false);

        var workers = Enumerable.Range(1, 4).Select(id => Task.Run(() =>
        {
            ThreadInfo.Log($"  worker {id}: жду тикета");
            gate.WaitOne();
            ThreadInfo.Log($"  worker {id}: получил, пошёл");
        })).ToArray();

        await Task.Delay(200);
        for (var i = 0; i < 4; i++)
        {
            Console.WriteLine($"   Set() #{i + 1}");
            gate.Set();
            await Task.Delay(150);
        }
        await Task.WhenAll(workers);
    }

    private static async Task DemoTaskCompletionSource()
    {
        Console.WriteLine("C) TaskCompletionSource - 'ручной' сигнал для async-кода:");
        var tcs = new TaskCompletionSource<int>();

        _ = Task.Run(async () =>
        {
            await Task.Delay(300);
            ThreadInfo.Log("  producer: SetResult(42)");
            tcs.SetResult(42);
        });

        ThreadInfo.Log("  consumer: await tcs.Task - НЕ блокируем поток");
        var result = await tcs.Task;
        ThreadInfo.Log($"  consumer: получил {result}");
    }
}
