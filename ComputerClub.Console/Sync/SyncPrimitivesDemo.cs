using Out = System.Console;   // псевдонім: у рішенні є простір імен ComputerClub.Console

namespace ComputerClub.Sync;

/// <summary>Приклади примітивів синхронізації (у контексті комп'ютерного клубу).</summary>
public static class SyncPrimitivesDemo
{
    public static async Task RunAllAsync()
    {
        Out.WriteLine("\n=== 6. Примітиви синхронізації ===");
        LockDemo();
        InterlockedDemo();
        await SemaphoreSlimDemoAsync();
        AutoResetEventDemo();
        ReaderWriterLockDemo();
    }

    // lock: 100 000 паралельних поповнень каси клубу
    private static void LockDemo()
    {
        int unsafeCash = 0, safeCash = 0;
        var gate = new object();

        Parallel.For(0, 100_000, _ =>
        {
            unsafeCash++;                       // гонка: частина оновлень губиться
            lock (gate) { safeCash++; }         // безпечно
        });

        Out.WriteLine($"[lock] каса без lock: {unsafeCash}, з lock: {safeCash} (очікується 100000)");
    }

    // Interlocked: атомарний лічильник відвідувачів без блокування
    private static void InterlockedDemo()
    {
        int visitors = 0;
        Parallel.For(0, 100_000, _ => Interlocked.Increment(ref visitors));
        Out.WriteLine($"[Interlocked] відвідувачів: {visitors}");
    }

    // SemaphoreSlim: у клубі лише 3 вільні місця - решта клієнтів чекає
    private static async Task SemaphoreSlimDemoAsync()
    {
        using var seats = new SemaphoreSlim(3);
        int inside = 0, maxInside = 0;

        var clients = Enumerable.Range(1, 10).Select(async _ =>
        {
            await seats.WaitAsync();
            try
            {
                int now = Interlocked.Increment(ref inside);
                int seen;
                while (now > (seen = Volatile.Read(ref maxInside)))
                    Interlocked.CompareExchange(ref maxInside, now, seen);

                await Task.Delay(100);
                Interlocked.Decrement(ref inside);
            }
            finally { seats.Release(); }
        });
        await Task.WhenAll(clients);

        Out.WriteLine($"[SemaphoreSlim] 10 клієнтів, максимум одночасно за ПК: {maxInside} (місць 3)");
    }

    // AutoResetEvent: адміністратор сигналізує, що ПК звільнився
    private static void AutoResetEventDemo()
    {
        using var pcFree = new AutoResetEvent(false);
        string info = "";

        var waiting = new Thread(() =>
        {
            pcFree.WaitOne();
            Out.WriteLine($"[AutoResetEvent] клієнт дочекався: \"{info}\"");
        });
        waiting.Start();

        Thread.Sleep(200);
        info = "ПК Alpha-1 звільнився";
        pcFree.Set();
        waiting.Join();
    }

    // ReaderWriterLockSlim: багато читачів списку сеансів АБО один письменник
    private static void ReaderWriterLockDemo()
    {
        var rw = new ReaderWriterLockSlim();
        var log = new List<int>();

        Parallel.For(0, 1000, i =>
        {
            if (i % 10 == 0)
            {
                rw.EnterWriteLock();
                try { log.Add(i); } finally { rw.ExitWriteLock(); }
            }
            else
            {
                rw.EnterReadLock();
                try { _ = log.Count; } finally { rw.ExitReadLock(); }
            }
        });

        Out.WriteLine($"[ReaderWriterLockSlim] записів у журналі: {log.Count} (очікується 100)");
    }
}
