namespace AsyncVsThreadingDemo.Demos;

// ThreadLocal<T> и AsyncLocal<T> похожи, но решают РАЗНЫЕ задачи.
//
//   ThreadLocal<T>  - у каждого ПОТОКА свой экземпляр.
//                     После await поток может смениться → значение "потеряется".
//                     Хорошо для: пер-поточных счётчиков, кешей в чисто многопоточном коде.
//
//   AsyncLocal<T>   - значение привязано к логическому потоку выполнения (ExecutionContext).
//                     Сохраняется ЧЕРЕЗ await, ChannelReader, Task.Run и т.д.
//                     Это база для CorrelationId, ILogger scope, HttpContext.Current и т.п.
//
// Для мобильщика: если хочешь протащить CorrelationId/UserId через все API-вызовы - AsyncLocal.
internal static class Demo16_ThreadLocalVsAsyncLocal
{
    private static readonly ThreadLocal<string> ThreadValue = new(() => "не задано");
    private static readonly AsyncLocal<string> AsyncValue = new();

    public static async Task RunAsync()
    {
        Console.WriteLine("A) ThreadLocal<T>: значение НЕ переживает смену потока через await\n");

        ThreadValue.Value = "main-value";
        AsyncValue.Value = "main-correlation-id";

        ThreadInfo.Log($"  до await: ThreadLocal='{ThreadValue.Value}', AsyncLocal='{AsyncValue.Value}'");

        await Task.Delay(100); // continuation скорее всего на ДРУГОМ потоке

        ThreadInfo.Log($"  после await: ThreadLocal='{ThreadValue.Value}', AsyncLocal='{AsyncValue.Value}'");
        Console.WriteLine("    ↑ AsyncLocal сохранился, ThreadLocal обнулился (новый поток).");

        Console.WriteLine();
        Console.WriteLine("B) AsyncLocal протекает через Task.Run и параллельные ветки:\n");

        AsyncValue.Value = "request-42";

        await Task.WhenAll(
            Task.Run(async () =>
            {
                ThreadInfo.Log($"  task A видит CorrelationId = '{AsyncValue.Value}'");
                AsyncValue.Value = "request-42 / branch-A"; // локальная мутация в этой ветке
                await Task.Delay(50);
                ThreadInfo.Log($"  task A после мутации = '{AsyncValue.Value}'");
            }),
            Task.Run(async () =>
            {
                await Task.Delay(20);
                ThreadInfo.Log($"  task B видит CorrelationId = '{AsyncValue.Value}' (мутация ветки A сюда НЕ протекает)");
            })
        );

        ThreadInfo.Log($"  после WhenAll в родителе: '{AsyncValue.Value}' (мутации детей не вернулись наверх)");

        Console.WriteLine();
        Console.WriteLine("Практика и Dart-аналогия:");
        Console.WriteLine("  - В Dart есть Zone - концепция один-в-один. Zone.current.fork(...) + zoneValues -");
        Console.WriteLine("    значения путешествуют по async-цепочке вместе с future, как AsyncLocal в .NET.");
        Console.WriteLine("  - В нашем бэке мы кладём UserId/CorrelationId/TraceId в AsyncLocal на старте запроса,");
        Console.WriteLine("    и весь логгер видит их во всех await-цепочках. При инциденте ты приходишь к нам");
        Console.WriteLine("    с TraceId из заголовка, и мы находим весь путь запроса за 10 секунд.");
        Console.WriteLine("  - ILogger.BeginScope, HttpContext, System.Diagnostics.Activity - всё на AsyncLocal внутри.");
        Console.WriteLine("  - ThreadLocal в async-коде почти всегда баг. Если увидел его у себя - говори мне, всех уволим.");
    }
}
