using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>One file in the robots folder. Plan is null when Problem says why it can't be used.</summary>
    public sealed class RobotFile
    {
        public string Name, Path, Problem;
        public RobotPlan Plan;
        public DateTime Saved;
    }

    /// <summary>
    /// The designed opponents (RSB-T46), one RobotPlan to a file in the folder Robot Studio uses, by the Studio's own rules
    /// (RobotLibrary): a robot is called what its file is called, so names are held to what is safe as one. Files can come
    /// from anyone, so each is measured before it's read and cleaned before it's used.
    /// </summary>
    public static class RobotFiles
    {
        public const int MaxName = 24;
        const string Schema = "scrapfighter.robot/1", Extension = ".json";
        const long MaxBytes = 64 * 1024;
        const int MostFiles = 200;

        public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MindAttic", "ScrapFighter", "Robots");

        /// <summary>Newest first.</summary>
        public static readonly List<RobotFile> All = new List<RobotFile>();
        /// <summary>Nothing is written or deleted this session; changes last until the game closes.</summary>
        public static bool ReadOnly { get; set; }
        /// <summary>Why the folder can't be read, or null.</summary>
        public static string FolderProblem { get; private set; }
        static bool read;

        public static void Refresh()
        {
            if (ReadOnly && read) return;
            read = true;
            All.Clear();
            FolderProblem = null;
            try
            {
                if (!Directory.Exists(Folder)) return;
                var files = new List<FileInfo>(new DirectoryInfo(Folder).GetFiles("*" + Extension));
                files.RemoveAll(f => !string.Equals(f.Extension, Extension, StringComparison.OrdinalIgnoreCase));
                files.Sort((a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
                for (int i = 0; i < files.Count && i < MostFiles; i++) All.Add(Read(files[i]));
            }
            catch (Exception e)
            {
                FolderProblem = "The robots folder can't be read";
                Debug.LogError("[ScrapFighter] " + Folder + ": " + e.Message);
            }
        }

        /// <summary>Something to look at in a session that saves nothing and has no robots on disk (-workshop opponents).</summary>
        public static void Samples(int n)
        {
            Refresh();
            if (!ReadOnly || All.Count > 0) return;
            for (int i = 0; i < n; i++)
            {
                RobotPlan p = Designs.Random(k => UnityEngine.Random.Range(0, k));
                p.name = FreeName(p.name);
                Save(p);
            }
        }

        static RobotFile Read(FileInfo info)
        {
            string name = Tidy(Path.GetFileNameWithoutExtension(info.Name));
            var f = new RobotFile { Name = name, Path = info.FullName, Saved = info.LastWriteTimeUtc };
            if (NameProblem(name) != null)
            {
                f.Name = Plain(name);
                f.Problem = "Its file name won't do. Letters, digits, spaces, - and _ only";
                return f;
            }
            f.Plan = Load(info.FullName, out f.Problem);
            // The name is the file's: one edited to something else would save over another robot.
            if (f.Plan != null) f.Plan.name = name;
            return f;
        }

        /// <summary>One robot off the disk, cleaned; null, with why, when it can't be used.</summary>
        public static RobotPlan Load(string path, out string problem)
        {
            problem = null;
            try
            {
                string text;
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    // Measured on the open file, so it can't grow in between.
                    if (stream.Length > MaxBytes) { problem = "Too big to be a robot"; return null; }
                    var bytes = new byte[(int)stream.Length];
                    int n = 0, got;
                    while (n < bytes.Length && (got = stream.Read(bytes, n, bytes.Length - n)) > 0) n += got;
                    using (var reader = new StreamReader(new MemoryStream(bytes, 0, n), Encoding.UTF8)) text = reader.ReadToEnd();
                }
                RobotPlan plan = JsonUtility.FromJson<RobotPlan>(text);
                if (plan == null || plan.schema != Schema) { problem = "Not a robot this game knows"; return null; }
                string name = Tidy(plan.name);
                plan = Designs.Clean(plan);
                if (plan == null) { problem = "Its base fighter isn't in the game"; return null; }
                plan.name = NameProblem(name) == null ? name : plan.@base;
                return plan;
            }
            catch (ArgumentException) { problem = "The file is damaged"; }
            catch (Exception e)
            {
                problem = "The file can't be read";
                Debug.LogError("[ScrapFighter] " + path + ": " + e.Message);
            }
            return null;
        }

        // ---------------------------------------------------------------- names

        /// <summary>The name as it's shown and saved: capitals, single spaces.</summary>
        public static string Tidy(string name) =>
            string.Join(" ", (name ?? "").ToUpperInvariant().Split((char[])null, StringSplitOptions.RemoveEmptyEntries));

        static bool LetterOrDigit(char c) => (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');

        /// <summary>A stranger's file name, safe to draw.</summary>
        static string Plain(string name)
        {
            var s = new StringBuilder();
            foreach (char c in name)
            {
                if (s.Length == MaxName) break;
                s.Append(LetterOrDigit(c) || c == ' ' || c == '-' || c == '_' ? c : '?');
            }
            return s.ToString();
        }

        /// <summary>Why a tidied name can't be used; null when it can.</summary>
        public static string NameProblem(string name)
        {
            if (name.Length == 0) return "Give it a name";
            if (name.Length > MaxName) return "Up to " + MaxName + " letters";
            foreach (char c in name)
                if (!LetterOrDigit(c) && c != ' ' && c != '-' && c != '_') return "Letters, digits, spaces, - and _ only";
            if (!LetterOrDigit(name[0])) return "Start it with a letter or a digit";
            bool port = name.Length == 4 && (name.StartsWith("COM", StringComparison.Ordinal) || name.StartsWith("LPT", StringComparison.Ordinal)) && char.IsDigit(name[3]);
            if (port || name == "CON" || name == "PRN" || name == "AUX" || name == "NUL") return "Windows keeps that name for itself";
            if (Workshop.Fighter(name) != null) return "That's one of the circuit's fighters";
            return null;
        }

        public static RobotFile Find(string name) => All.Find(f => f.Name == name);

        static string PathOf(string name) => Path.Combine(Folder, name + Extension);

        static bool Taken(string name) => Find(name) != null || (!ReadOnly && File.Exists(PathOf(name)));

        /// <summary>The stem, or the first of "stem MK2", "stem MK3" ... that nothing is saved under. The stem gives way when it's too long.</summary>
        public static string FreeName(string stem)
        {
            for (int n = 1; ; n++)
            {
                string tail = n == 1 ? "" : " MK" + n;
                string name = stem.Substring(0, Math.Min(stem.Length, MaxName - tail.Length)).TrimEnd() + tail;
                if (NameProblem(name) == null && !Taken(name)) return name;
                if (n > 9999) return name;
            }
        }

        // ---------------------------------------------------------------- saving

        /// <summary>Saves a robot under its own name; the answer is what went wrong, or null.</summary>
        public static string Save(RobotPlan plan)
        {
            string problem = NameProblem(plan.name);
            if (problem != null) return problem;
            RobotFile f = Find(plan.name);
            string path = f != null ? f.Path : PathOf(plan.name);
            if (!ReadOnly)
            {
                try
                {
                    Directory.CreateDirectory(Folder);
                    // Written beside it first, so a crash never leaves half a robot.
                    string draft = path + ".new";
                    File.WriteAllText(draft, JsonUtility.ToJson(plan, true), new UTF8Encoding(false));
                    if (File.Exists(path)) File.Replace(draft, path, null);
                    else File.Move(draft, path);
                }
                catch (Exception e)
                {
                    Debug.LogError("[ScrapFighter] can't save " + path + ": " + e.Message);
                    return "It couldn't be saved";
                }
            }
            if (f == null) All.Insert(0, f = new RobotFile { Name = plan.name, Path = path });
            f.Plan = plan;
            f.Problem = null;
            f.Saved = DateTime.UtcNow;
            return null;
        }

        /// <summary>Saves it under another name and drops the old file.</summary>
        public static string Rename(RobotPlan plan, string name)
        {
            name = Tidy(name);
            if (name == plan.name) return null;
            string problem = NameProblem(name);
            if (problem != null) return problem;
            if (Taken(name)) return "You already have a " + name;
            string old = plan.name;
            RobotPlan renamed = Designs.Copy(plan);
            renamed.name = name;
            problem = Save(renamed);
            if (problem != null) return problem;
            RobotFile f = Find(old);
            return f != null ? Delete(f) : null;
        }

        public static string Delete(RobotFile f)
        {
            if (!ReadOnly)
            {
                try { File.Delete(f.Path); }
                catch (Exception e)
                {
                    Debug.LogError("[ScrapFighter] can't delete " + f.Path + ": " + e.Message);
                    return "It couldn't be deleted";
                }
            }
            All.Remove(f);
            return null;
        }
    }
}
