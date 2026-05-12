namespace AsyncVsThreadingDemo.Demos;

// САМОЕ ВАЖНОЕ ЗАБЛУЖДЕНИЕ В ИНДУСТРИИ:
// "async" != "новый поток". Это две РАЗНЫЕ вещи, которые путают примерно все.
// Метод async выполняется СИНХРОННО на вызывающем потоке ровно до первого await,
// который реально вернёт незавершённую задачу.
// Если await на уже завершённой задаче - даже переключения нет, всё идёт прямой строкой.
//
// Хорошая новость для Макса: в Dart всё работает АБСОЛЮТНО ТАК ЖЕ.
// async/await в Dart переписан с C# почти один-в-один. Future.delayed() = Task.Delay,
// await Future до первого реального ожидания - синхронный, после - event loop.
// Так что эта интуиция у тебя уже есть, тебе только запомнить, что в .NET под капотом
// могут быть РЕАЛЬНЫЕ потоки, а в Dart только один main isolate с event loop.
internal static class Demo03_AsyncIsNotThread
{
    public static async Task RunAsync()
    {
        ThreadInfo.Log("Вызываем async-метод без 'тяжёлого' await...");
        await DoAsyncWorkWithoutRealAwait();
        ThreadInfo.Log("Вернулись. Тот же поток. Никакого пула.");

        Console.WriteLine();
        Console.WriteLine("Сейчас тот же метод, но с реальным await Task.Delay:");

        ThreadInfo.Log("До вызова DoAsyncWorkWithRealAwait()");
        await DoAsyncWorkWithRealAwait();
        ThreadInfo.Log("После - заметь, поток может быть ДРУГОЙ.");

        Console.WriteLine();
        Console.WriteLine("Вывод, Максик: async - это про ОТПУСКАНИЕ потока во время ожидания, а не про новый поток.");
        Console.WriteLine("Сам компилятор переписывает метод в state machine; await - это точка приостановки.");
        Console.WriteLine("Если кто-то на собесе скажет 'async создаёт поток' - мы медленно качаем головой и отправляем кандидата учиться.");
    }

    private static async Task DoAsyncWorkWithoutRealAwait()
    {
        ThreadInfo.Log("  async-метод: до await. Я выполняюсь на потоке вызвавшего.");
        await Task.CompletedTask; // уже завершён - продолжение идёт синхронно
        ThreadInfo.Log("  async-метод: после await Task.CompletedTask - тот же поток.");
    }

    private static async Task DoAsyncWorkWithRealAwait()
    {
        ThreadInfo.Log("  async-метод: до await Task.Delay. Этот поток сейчас уйдёт обратно.");
        await Task.Delay(200);
        ThreadInfo.Log("  async-метод: после await. Это уже continuation, поток из пула.");
    }
}
