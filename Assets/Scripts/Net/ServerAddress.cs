using System;
using System.IO;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// Where the room server is (RSB-T60): -server URL, or else the first line of server.txt beside the game, which the build
    /// writes from the hosting settings. Neither, and online play isn't set up in this copy. The address stays out of the log.
    /// </summary>
    public static class ServerAddress
    {
        static string found;

        /// <summary>The socket's address, or empty.</summary>
        public static string Url => found ?? (found = Tidy(Read()));

        static string Read()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-server");
            if (i >= 0 && i + 1 < args.Length) return args[i + 1];
            try
            {
                string file = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? "", "server.txt");
                if (!File.Exists(file)) return "";
                foreach (string line in File.ReadAllLines(file))
                    if (line.Trim() != "" && !line.TrimStart().StartsWith("#")) return line;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError("[ScrapFighter] server.txt can't be read: " + e.Message);
            }
            return "";
        }

        /// <summary>A web address becomes the socket's: https://host is wss://host/ws.</summary>
        public static string Tidy(string s)
        {
            s = (s ?? "").Trim();
            if (s.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) s = "wss://" + s.Substring(8);
            else if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) s = "ws://" + s.Substring(7);
            if (!Uri.TryCreate(s, UriKind.Absolute, out Uri u) || u.Scheme != "ws" && u.Scheme != "wss") return "";
            return u.AbsolutePath == "/" ? s.TrimEnd('/') + "/ws" : s;
        }
    }
}
