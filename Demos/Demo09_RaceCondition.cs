namespace AsyncVsThreadingDemo.Demos;

// Зачем вообще нужны механизмы синхронизации? Чтобы избежать race condition.
// Несколько потоков читают/пишут одну переменную, операция counter++ НЕ атомарна:
//   1) прочитать; 2) +1; 3) записать. Между ними может вклиниться другой поток.
internal static class Demo09_RaceCondition
{
    public static async Task RunAsync()
    {
        const int threads = 8;
        const int iterations = 1_000_000;
        const int expected = threads * iterations;

        var counter = 0;

        await Task.WhenAll(Enumerable.Range(0, threads).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < iterations; i++)
                counter++; // НЕТ синхронизации, гонка
        })));

        Console.WriteLine($"Ожидалось:  {expected:N0}");
        Console.WriteLine($"Получилось: {counter:N0}");
        Console.WriteLine($"Потеряно:   {(expected - counter):N0} инкрементов из-за гонки.");
        Console.WriteLine();
        Console.WriteLine("Макс, обрати внимание: counter++ это не одна операция, а ТРИ:");
        Console.WriteLine("  1) прочитал значение; 2) прибавил 1; 3) записал обратно.");
        Console.WriteLine("Между шагами 1 и 3 другой поток успевает влезть со своим counter++.");
        Console.WriteLine();
        Console.WriteLine("Shared mutable state + многопоточность без синхронизации = баг, который");
        Console.WriteLine("воспроизводится один раз в неделю, только в проде, и только когда ты в отпуске.");
        Console.WriteLine();
        Console.WriteLine("Макс, важный момент про Dart: у тебя такого УЖЕ нет. В Dart изоляты не шарят память,");
        Console.WriteLine("значит и гоняться нечему - дизайн языка отрезал этот класс багов целиком.");
        Console.WriteLine("Но в .NET потоки делят ВСЁ, поэтому следующие демки - как мы (бэкенд) с этим живём.");
    }
}
