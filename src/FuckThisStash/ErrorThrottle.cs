using System;
using System.Threading;

namespace FuckThisStash;

/// <summary>
/// Reports exceptions of code that runs often (patch bodies, Update) without flooding the log: the first one at once,
/// then at most one per interval, with the number suppressed in between. Safe to call from any thread.
/// </summary>
internal sealed class ErrorThrottle(string source)
{
    private const long IntervalMilliseconds = 10_000;

    private long _nextReport;
    private int _suppressed;

    internal void Report(Exception exception)
    {
        var now = Environment.TickCount64;
        var next = Interlocked.Read(ref _nextReport);
        if (now < next || Interlocked.CompareExchange(ref _nextReport, now + IntervalMilliseconds, next) != next)
        {
            Interlocked.Increment(ref _suppressed);
            return;
        }

        var suppressed = Interlocked.Exchange(ref _suppressed, 0);
        Plugin.Log.LogError($"{source} failed ({suppressed} earlier error(s) not logged): {exception}");
    }
}
