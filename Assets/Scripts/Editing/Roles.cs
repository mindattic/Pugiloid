using System;
using System.Collections.Generic;

namespace ScrapJockey
{
    /// <summary>
    /// The job a jockey gives the robot they fight with (RSB-T84). Each trades a little of one stat for a little of another, and
    /// the first changes nothing. It belongs to the jockey, not to the plan: it isn't in a robot's file or on the wire.
    /// </summary>
    public static class Roles
    {
        public const string AllRounder = "ALL-ROUNDER";

        struct Role
        {
            public string Name, Line;
            public float[] Percent;     // power, speed, armour, charge, balance
        }

        static readonly Role[] roles =
        {
            new Role { Name = AllRounder, Line = "What its parts make it, no more and no less", Percent = new[] { 0f, 0f, 0f, 0f, 0f } },
            new Role { Name = "BRAWLER", Line = "Stands close and hits hard. Slow, and soon tired", Percent = new[] { 5f, -5f, 3f, -3f, 0f } },
            new Role { Name = "OUT-BOXER", Line = "Quick hands, light feet, a softer punch", Percent = new[] { -5f, 5f, -3f, 0f, 3f } },
            new Role { Name = "COUNTER", Line = "Always has a punch saved. Hates being hit", Percent = new[] { 0f, 3f, -5f, 5f, -3f } },
            new Role { Name = "TANK", Line = "Takes it all day. In no hurry to give it back", Percent = new[] { -4f, -4f, 6f, 0f, 2f } },
        };

        public static List<string> All
        {
            get
            {
                var list = new List<string>();
                foreach (Role r in roles) list.Add(r.Name);
                return list;
            }
        }

        static Role Find(string name)
        {
            foreach (Role r in roles) if (r.Name == name) return r;
            return roles[0];
        }

        /// <summary>A role there is: the all-rounder for anything unknown.</summary>
        public static string Clean(string name) => Find(name).Name;
        public static string LineOf(string name) => Find(name).Line;

        /// <summary>What a robot comes to in a role, held to what any robot can be.</summary>
        public static RobotStats On(string role, RobotStats s)
        {
            float[] p = Find(role).Percent;
            s.Power = Hold(s.Power + p[0] * 0.01f);
            s.Speed = Hold(s.Speed + p[1] * 0.01f);
            s.Armour = Hold(s.Armour + p[2] * 0.01f);
            s.Charge = Hold(s.Charge + p[3] * 0.01f);
            s.Balance = Hold(s.Balance + p[4] * 0.01f);
            return s;
        }

        static float Hold(float v) => Math.Max(PartStats.Least, Math.Min(PartStats.Most, v));
    }
}
