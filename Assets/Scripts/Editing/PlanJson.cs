using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ScrapFighter
{
    /// <summary>
    /// A RobotPlan as text and back (RSB-T74). The game has Unity's JsonUtility and the Studio .NET's own, which space a file
    /// differently and disagree about odd ones, so both use this. It writes just what JsonUtility did.
    /// </summary>
    public static class PlanJson
    {
        const int Deepest = 16;

        public static string Write(RobotPlan p)
        {
            var s = new StringBuilder("{\n");
            void Line(string key, string value, bool last = false) => s.Append("    \"").Append(key).Append("\": ").Append(value).Append(last ? "\n" : ",\n");
            Line("schema", Quoted(p.schema));
            Line("name", Quoted(p.name));
            Line("base", Quoted(p.@base));
            if (p.parts == null || p.parts.Count == 0) Line("parts", "[]");
            else
            {
                s.Append("    \"parts\": [\n");
                for (int i = 0; i < p.parts.Count; i++)
                    s.Append("        {\n            \"slot\": ").Append(Quoted(p.parts[i].slot)).Append(",\n            \"from\": ").Append(Quoted(p.parts[i].from))
                     .Append(i < p.parts.Count - 1 ? "\n        },\n" : "\n        }\n");
                s.Append("    ],\n");
            }
            Line("moves", Quoted(p.moves));
            Line("special", Quoted(p.special));
            Line("quirk", Quoted(p.quirk));
            Line("toughness", Digits(p.toughness));
            Line("speed", Digits(p.speed));
            Line("aggression", Digits(p.aggression));
            Line("specials", Digits(p.specials), true);
            return s.Append('}').ToString();
        }

        static string Digits(int v) => v.ToString(CultureInfo.InvariantCulture);

        static string Quoted(string v)
        {
            var s = new StringBuilder("\"");
            foreach (char c in v ?? "")
                if (c == '"' || c == '\\') s.Append('\\').Append(c);
                else if (c < ' ') s.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else s.Append(c);
            return s.Append('"').ToString();
        }

        /// <summary>
        /// Reads a plan. Things it doesn't know are passed over, and something of the wrong kind counts as not there. Text that
        /// isn't one JSON object is a FormatException.
        /// </summary>
        public static RobotPlan Read(string text)
        {
            var r = new Reader(text);
            if (!(r.Whole() is Dictionary<string, object> o)) throw new FormatException("Not an object");
            var p = new RobotPlan
            {
                schema = Text(o, "schema"), name = Text(o, "name"), @base = Text(o, "base"),
                moves = Text(o, "moves"), special = Text(o, "special"), quirk = Text(o, "quirk"),
                toughness = Number(o, "toughness"), speed = Number(o, "speed"), aggression = Number(o, "aggression"), specials = Number(o, "specials")
            };
            if (o.TryGetValue("parts", out object parts) && parts is List<object> list)
                foreach (object part in list)
                    if (part is Dictionary<string, object> c) p.parts.Add(new SlotChoice { slot = Text(c, "slot"), from = Text(c, "from") });
            return p;
        }

        static string Text(Dictionary<string, object> o, string key) => o.TryGetValue(key, out object v) && v is string s ? s : "";
        static int Number(Dictionary<string, object> o, string key) => o.TryGetValue(key, out object v) && v is double d ? (int)Math.Max(-1000.0, Math.Min(1000.0, d)) : 0;

        /// <summary>Just enough of a JSON reader: objects, lists, strings, numbers (doubles), true, false and null.</summary>
        sealed class Reader
        {
            readonly string s;
            int at;

            public Reader(string text) => s = text;

            public object Whole()
            {
                object v = Value(0);
                if (Next() != '\0' || at < s.Length) throw Bad();
                return v;
            }

            FormatException Bad() => new FormatException("Bad JSON at " + at);

            /// <summary>The next character that isn't a space, left where it is; '\0' at the end.</summary>
            char Next()
            {
                while (at < s.Length && (s[at] == ' ' || s[at] == '\t' || s[at] == '\r' || s[at] == '\n')) at++;
                return at < s.Length ? s[at] : '\0';
            }

            bool Took(char c)
            {
                if (Next() != c) return false;
                at++;
                return true;
            }

            void Need(char c)
            {
                if (!Took(c)) throw Bad();
            }

            object Value(int deep)
            {
                if (deep > Deepest) throw Bad();
                switch (Next())
                {
                    case '{':
                        at++;
                        var o = new Dictionary<string, object>();
                        if (Took('}')) return o;
                        do
                        {
                            Next();
                            string key = String();
                            Need(':');
                            o[key] = Value(deep + 1);
                        }
                        while (Took(','));
                        Need('}');
                        return o;
                    case '[':
                        at++;
                        var list = new List<object>();
                        if (Took(']')) return list;
                        do list.Add(Value(deep + 1)); while (Took(','));
                        Need(']');
                        return list;
                    case '"': return String();
                    case 't': return Word("true", true);
                    case 'f': return Word("false", false);
                    case 'n': return Word("null", null);
                    default:
                        int from = at;
                        while (at < s.Length && (char.IsDigit(s[at]) || "+-.eE".IndexOf(s[at]) >= 0)) at++;
                        if (!double.TryParse(s.Substring(from, at - from), NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) throw Bad();
                        return d;
                }
            }

            object Word(string word, object value)
            {
                if (string.CompareOrdinal(s, at, word, 0, word.Length) != 0) throw Bad();
                at += word.Length;
                return value;
            }

            string String()
            {
                if (at >= s.Length || s[at++] != '"') throw Bad();
                var b = new StringBuilder();
                while (true)
                {
                    if (at >= s.Length) throw Bad();
                    char c = s[at++];
                    if (c == '"') return b.ToString();
                    if (c != '\\') { b.Append(c); continue; }
                    if (at >= s.Length) throw Bad();
                    c = s[at++];
                    int plain = "\"\\/bfnrt".IndexOf(c);
                    if (plain >= 0) { b.Append("\"\\/\b\f\n\r\t"[plain]); continue; }
                    if (c != 'u' || at + 4 > s.Length || !ushort.TryParse(s.Substring(at, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort code)) throw Bad();
                    b.Append((char)code);
                    at += 4;
                }
            }
        }
    }
}
