namespace AsyncVsThreadingDemo.Demos;

internal static class ThreadInfo
{
    public static void Log(string message)
    {
        var thread = Thread.CurrentThread;
        var kind = thread.IsThreadPoolThread ? "pool   " : "non-pool";
        var background = thread.IsBackground ? "bg" : "fg";
        Console.WriteLine($"[t={DateTime.Now:HH:mm:ss.fff}] [thread #{thread.ManagedThreadId,3} {kind} {background}] {message}");
    }
}
