#nullable enable
using System.Diagnostics;

namespace ScrapFighter.Server;

/// <summary>So many at once, refilled at so many a second.</summary>
public sealed class Allowance
{
    readonly double most, perSecond;
    double left;
    long at = Stopwatch.GetTimestamp();

    public Allowance(double most, double perSecond) { this.most = left = most; this.perSecond = perSecond; }

    double Now => Math.Min(most, left + Stopwatch.GetElapsedTime(at).TotalSeconds * perSecond);
    public bool Full => Now >= most;

    public bool Take()
    {
        left = Now;
        at = Stopwatch.GetTimestamp();
        if (left < 1) return false;
        left--;
        return true;
    }
}

/// <summary>How much of the server any one address can have.</summary>
public sealed class Limits
{
    public const int Connections = 1000, Rooms = 200, Watchers = 20;
    /// <summary>A household, or a small event behind one address. The bots all come from one, and lift it.</summary>
    public const int PerAddress = 12;
    public int AtOnce = PerAddress;

    sealed class Caller
    {
        public int Now;
        public readonly Allowance Knocks = new(30, 0.5);
    }

    readonly Dictionary<string, Caller> callers = [];

    public bool Enter(string from)
    {
        lock (callers)
        {
            if (!callers.TryGetValue(from, out Caller? c)) callers[from] = c = new Caller();
            if (c.Now >= AtOnce || AtOnce == PerAddress && !c.Knocks.Take()) return false;
            c.Now++;
            return true;
        }
    }

    public void Exit(string from)
    {
        lock (callers)
        {
            if (callers.TryGetValue(from, out Caller? c)) c.Now--;
            if (callers.Count < 1000) return;
            foreach (string old in callers.Where(k => k.Value.Now == 0 && k.Value.Knocks.Full).Select(k => k.Key).ToArray()) callers.Remove(old);
        }
    }
}
