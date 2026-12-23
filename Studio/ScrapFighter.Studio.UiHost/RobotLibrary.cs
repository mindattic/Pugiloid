#nullable enable
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ScrapFighter.Studio.UiHost;

/// <summary>One file in the robots folder; Robot is null when Problem says why it can't be used.</summary>
public sealed record SavedFile(string File, string Name, Robot? Robot, DateTime SavedUtc, string? Problem);

/// <summary>
/// The saved robots: one RobotPlan per file, which the game reads with Unity's JsonUtility. A robot's name is its file
/// name, so names are held to what is safe as one.
/// </summary>
public sealed class RobotLibrary(string folder)
{
    public const int MaxName = 24;
    const string Schema = "scrapfighter.robot/1", Extension = ".json";
    const long MaxBytes = 64 * 1024;

    static readonly JsonSerializerOptions Json = new() { IncludeFields = true, WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static readonly HashSet<string> Reserved = new(
        ["CON", "PRN", "AUX", "NUL", .. Enumerable.Range(0, 10).SelectMany(i => new[] { $"COM{i}", $"LPT{i}" })], StringComparer.OrdinalIgnoreCase);

    public static string DefaultFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MindAttic", "ScrapFighter", "Robots");

    public string Folder { get; } = folder;

    /// <summary>The name as it will be shown and saved: capitals, single spaces.</summary>
    public static string Tidy(string? name) =>
        string.Join(' ', (name ?? "").ToUpperInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Why a tidied name can't be used; null when it can.</summary>
    public static string? NameProblem(string name)
    {
        if (name.Length == 0) return "Give the robot a name.";
        if (name.Length > MaxName) return $"A name can have up to {MaxName} characters.";
        if (!name.All(c => char.IsAsciiLetterOrDigit(c) || c is ' ' or '-' or '_')) return "Use letters, digits, spaces, - and _ only.";
        if (!char.IsAsciiLetterOrDigit(name[0])) return "Start the name with a letter or a digit.";
        if (Reserved.Contains(name)) return $"Windows keeps the name {name} for itself. Pick another.";
        if (Workshop.Fighter(name) is not null) return $"{name} is one of the game's own fighters. Pick another name.";
        return null;
    }

    /// <summary>Every robot in the folder, newest first. A file that can't be read is listed with the reason.</summary>
    public List<SavedFile> List() =>
        !Directory.Exists(Folder) ? [] : [.. new DirectoryInfo(Folder).EnumerateFiles("*" + Extension).Select(Read).OrderByDescending(f => f.SavedUtc)];

    /// <summary>The robot saved under a file name from List. Only a name that is really in the folder is ever opened.</summary>
    public SavedFile? Find(string file) => List().FirstOrDefault(f => string.Equals(f.File, file, StringComparison.OrdinalIgnoreCase));

    public bool Exists(string name) => File.Exists(PathOf(name));

    /// <summary>Where a robot with this name is saved. Throws on a name that isn't safe.</summary>
    public string PathOf(string name)
    {
        if (NameProblem(name) is { } problem) throw new ArgumentException(problem);
        return Path.Combine(Folder, name + Extension);
    }

    public void Save(Robot robot)
    {
        string path = PathOf(robot.Name), draft = path + ".new";
        Directory.CreateDirectory(Folder);
        // Written beside it first, so a crash never leaves half a robot.
        File.WriteAllText(draft, JsonSerializer.Serialize(robot.Plan(), Json), new UTF8Encoding(false));
        File.Move(draft, path, overwrite: true);
    }

    public void Delete(SavedFile saved) => File.Delete(Path.Combine(Folder, saved.File + Extension));

    /// <summary>The first of stem + tail that nothing is saved under; the stem gives way when the name gets too long.</summary>
    public string FreeName(string stem, IEnumerable<string> tails)
    {
        foreach (string tail in tails)
        {
            string name = stem[..Math.Min(stem.Length, MaxName - tail.Length)].TrimEnd() + tail;
            if (!Exists(name)) return name;
        }
        throw new InvalidOperationException("Every name is taken.");
    }

    static SavedFile Read(FileInfo info)
    {
        string file = Path.GetFileNameWithoutExtension(info.Name);
        SavedFile Bad(string why) => new(file, file, null, info.LastWriteTimeUtc, why);
        try
        {
            if (info.Length > MaxBytes) return Bad("Too big to be a robot.");
            var plan = JsonSerializer.Deserialize<RobotPlan>(File.ReadAllText(info.FullName), Json);
            if (plan is null || plan.schema != Schema) return Bad("Not a robot this Studio knows.");
            var robot = Robot.Of(plan);
            if (robot is null) return Bad($"Its base fighter, {plan.@base}, isn't in the game.");
            // The name is the file's; one edited by hand to something else would save over another robot.
            return new(file, file, robot with { Name = file }, info.LastWriteTimeUtc, null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return Bad(e is JsonException ? "The file is damaged." : "The file can't be read.");
        }
    }
}
