#nullable enable
using System.Diagnostics;
using System.Reflection;
using System.Text;

namespace ServoBout.Studio.UiHost;

/// <summary>What the Studio knows about the game on this machine.</summary>
public sealed record GameBuild(string? Exe, string Message, bool Ready);

/// <summary>Finds the newest build of ServoBout and starts it on a saved robot.</summary>
public static class GameExe
{
    /// <summary>The deployed copy, and the repo's own Unity build. A deploy names the exe after the repo.</summary>
    public static IEnumerable<string> Places()
    {
        yield return @"R:\Apps\Retro.ServoBout\ServoBout.exe";
        yield return @"R:\Apps\Retro.ServoBout\Retro.ServoBout.exe";
        if (Repo() is { } repo) yield return Path.Combine(repo, "Build", "Windows", "ServoBout.exe");
    }

    static string? Repo() => typeof(GameExe).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(a => a.Key == "GameRepo")?.Value;

    public static GameBuild Find(string? only = null)
    {
        string[] places = only is null ? [.. Places()] : [only];
        string? exe = places.Where(File.Exists).MaxBy(Built);
        if (exe is null) return new(null, $"The game isn't built on this computer. Looked for {string.Join(" and ", places)}.", false);
        return LoadsRobots(exe)
            ? new(exe, $"Starts {exe}", true)
            : new(exe, $"{exe} was built before the game could load robots. Rebuild the game to fight this one.", false);
    }

    // Unity stamps every player exe with the editor's date, so the game's own code says how new a build is.
    static DateTime Built(string exe) => new[] { exe, Code(exe) }.Where(File.Exists).Max(File.GetLastWriteTimeUtc);

    static string Code(string exe)
    {
        string beside = Path.Combine(Path.GetDirectoryName(exe)!, "Managed", "Assembly-CSharp.dll");
        return File.Exists(beside) ? beside : Path.Combine(Path.ChangeExtension(exe, null) + "_Data", "Managed", "Assembly-CSharp.dll");
    }

    /// <summary>False only when the game's code is there to read and never mentions the switch.</summary>
    static bool LoadsRobots(string exe)
    {
        try
        {
            string code = Code(exe);
            return !File.Exists(code) || File.ReadAllBytes(code).AsSpan().IndexOf(Encoding.Unicode.GetBytes("-robot")) >= 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return true; // being rebuilt right now
        }
    }

    public static void Start(string exe, string robotFile)
    {
        var start = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe)! };
        start.ArgumentList.Add("-robot");
        start.ArgumentList.Add(robotFile);
        using var game = Process.Start(start);
    }
}
