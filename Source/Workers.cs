using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Station workers: tourist-type Kerbals who are hired for a station, flown there as passengers, and stay for good.
    /// Commissioning takes them off the ship and out of the game, the same way contract mods remove passengers.
    /// </summary>
    public static class Workers
    {
        public const double Wage = 25000;
        public const string Trait = "MegaStationWorker";      // see Traits.cfg
        static readonly string[] Ordinary = { "Pilot", "Engineer", "Scientist" };
        static readonly System.Random dice = new System.Random();       // career cost of hiring one more

        static MegaScenario M { get { return MegaScenario.Instance; } }
        static KerbalRoster Roster { get { return HighLogic.CurrentGame == null ? null : HighLogic.CurrentGame.CrewRoster; } }

        /// <summary>Adds workers to the roster, where they can be put in a ship like any passenger.</summary>
        public static List<string> Hire(int n)
        {
            List<string> hired = new List<string>();
            if (Roster == null) return hired;
            for (int i = 0; i < n; i++)
            {
                ProtoCrewMember k = Roster.GetNewKerbal(Late.E<ProtoCrewMember.KerbalType>("Tourist"));
                if (k == null) continue;
                try { KerbalRoster.SetExperienceTrait(k, Trait); }
                catch (Exception e) { Debug.LogException(e); }      // still a perfectly good tourist
                M.workers.Add(k.name); hired.Add(k.name);
            }
            if (hired.Count > 0) Debug.Log("[Megastructures] Hired station workers: " + string.Join(", ", hired.ToArray()));
            return hired;
        }

        /// <summary>Forgets workers who are no longer in the game, for example because they died on the way.</summary>
        public static void Tidy()
        {
            if (Roster == null) return;
            HashSet<string> alive = new HashSet<string>();
            foreach (ProtoCrewMember k in Roster.Crew) alive.Add(k.name);
            M.workers.RemoveAll(w => !alive.Contains(w));
        }

        /// <summary>
        /// KSP picks jobs for new recruits from every job it knows, ours included. Anyone with our job who is
        /// not one of our tourist workers gets an ordinary one instead.
        /// </summary>
        public static void FixRecruits()
        {
            if (Roster == null) return;
            foreach (ProtoCrewMember k in Roster.Crew)
                if (k.trait == Trait && k.type.ToString() != "Tourist")
                {
                    string job = Ordinary[dice.Next(Ordinary.Length)];
                    KerbalRoster.SetExperienceTrait(k, job);
                    Debug.Log("[Megastructures] " + k.name + " was given the station worker job by KSP's recruiting. Now a " + job + ".");
                }
        }

        public static List<string> Aboard(Vessel v)
        {
            List<string> found = new List<string>();
            foreach (Part p in v.parts)
                foreach (ProtoCrewMember k in p.protoModuleCrew)
                    if (M.workers.Contains(k.name)) found.Add(k.name);
            return found;
        }

        /// <summary>Takes this many workers off the ship and out of the game. Returns their names.</summary>
        public static List<string> MoveIn(Vessel v, int n)
        {
            List<string> gone = new List<string>();
            foreach (Part p in v.parts)
                foreach (ProtoCrewMember k in p.protoModuleCrew.ToArray())
                {
                    if (gone.Count >= n || !M.workers.Contains(k.name)) continue;
                    p.RemoveCrewmember(k);
                    gone.Add(k.name);
                }
            foreach (string name in gone) { M.workers.Remove(name); Roster.Remove(name); }
            Debug.Log("[Megastructures] Moved into the station: " + string.Join(", ", gone.ToArray()));
            return gone;
        }

        /// <summary>Takes funds for hiring. The reason given to KSP is looked up by name, as it differs between versions.</summary>
        public static bool Pay(double amount) { return Pay(amount, "CrewRecruited"); }

        /// <summary>Takes funds, giving KSP the named reason if this version has it.</summary>
        public static bool Pay(double amount, string reason)
        {
            Funding f = Funding.Instance;
            if (f == null) return true;
            if (f.Funds < amount) return false;
            foreach (MethodInfo m in typeof(Funding).GetMethods())
            {
                ParameterInfo[] ps = m.GetParameters();
                if (m.Name != "AddFunds" || ps.Length != 2 || !ps[1].ParameterType.IsEnum) continue;
                Type reasons = ps[1].ParameterType;
                object why = Enum.IsDefined(reasons, reason) ? Enum.Parse(reasons, reason) : Enum.IsDefined(reasons, "CrewRecruited") ? Enum.Parse(reasons, "CrewRecruited") : Enum.ToObject(reasons, 0);
                m.Invoke(f, new object[] { -amount, why });
                return true;
            }
            throw new MissingMethodException("Funding", "AddFunds");
        }
    }
}
