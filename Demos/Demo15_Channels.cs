using System.Threading.Channels;

namespace AsyncVsThreadingDemo.Demos;

// System.Threading.Channels - современная типобезопасная producer/consumer очередь.
// Поток-производитель пишет, потребитель читает; всё неблокирующее, через await.
// По сути - замена BlockingCollection<T> для async-мира.
internal static class Demo15_Channels
{
    public static async Task RunAsync()
    {
        // Bounded - с лимитом 5. Если переполнен, WriteAsync ждёт (асинхронно).
        var channel = Channel.CreateBounded<int>(new BoundedChannelOptions(capacity: 5)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = true
        });

        var producer = Task.Run(async () =>
        {
            for (var i = 1; i <= 12; i++)
            {
                ThreadInfo.Log($"  producer: пишет {i}");
                await channel.Writer.WriteAsync(i);
                await Task.Delay(50);
            }
            channel.Writer.Complete();
            ThreadInfo.Log("  producer: Complete()");
        });

        var consumer = Task.Run(async () =>
        {
            await foreach (var item in channel.Reader.ReadAllAsync())
            {
                ThreadInfo.Log($"  consumer: получил {item}");
                await Task.Delay(150); // потребитель медленнее → producer будет ждать
            }
            ThreadInfo.Log("  consumer: канал закрыт, выходим");
        });

        await Task.WhenAll(producer, consumer);

        Console.WriteLine();
        Console.WriteLine("Что показал пример:");
        Console.WriteLine("  - Producer и consumer работают одновременно, но без явных блокировок.");
        Console.WriteLine("  - Bounded канал даёт backpressure: быстрый producer ждёт медленного consumer.");
        Console.WriteLine("  - Это масштабируется: можно N producers / M consumers.");
        Console.WriteLine();
        Console.WriteLine("Когда выбрать что:");
        Console.WriteLine("  - Очередь работы между корутинами/задачами → Channel<T>.");
        Console.WriteLine("  - Многопоточный sync-код, нужна простая блокирующая очередь → BlockingCollection<T>.");
        Console.WriteLine("  - Pub/Sub с несколькими подписчиками → не Channel; смотри MediatR/Rx/EventBus.");
    }
}
