using System;
using System.Collections.Generic;
using System.Globalization;

namespace Megastructures
{
    /// <summary>A finished or part-finished megastructure, saved with the game.</summary>
    public class Structure
    {
        public const string Elevator = "ELEVATOR", Ring = "RING";
        public string kind;
        public string body;
        public double lat, lon;       // elevator base
        public double radius;         // elevator: stationary radius. ring: orbit radius
        public List<uint> segments = new List<uint>();   // ring: ids of welded parts

        public const int SegmentsNeeded = 6;
        public bool Complete { get { return kind == Elevator || segments.Count >= SegmentsNeeded; } }

        CelestialBody cached;
        public CelestialBody Body
        {
            get
            {
                if (cached == null)
                    foreach (CelestialBody b in FlightGlobals.Bodies)
                        if (b.bodyName == body) cached = b;
                return cached;
            }
        }

        public void Save(ConfigNode n)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            n.AddValue("body", body);
            n.AddValue("lat", lat.ToString("R", c));
            n.AddValue("lon", lon.ToString("R", c));
            n.AddValue("radius", radius.ToString("R", c));
            foreach (uint id in segments) n.AddValue("segment", id.ToString(c));
        }

        public static Structure Load(ConfigNode n, string kind)
        {
            Structure s = new Structure { kind = kind, body = n.GetValue("body") };
            s.lat = Num(n, "lat"); s.lon = Num(n, "lon"); s.radius = Num(n, "radius");
            foreach (string v in n.GetValues("segment")) { uint id; if (uint.TryParse(v, out id)) s.segments.Add(id); }
            return s.body == null ? null : s;
        }

        public static double Num(ConfigNode n, string key)
        {
            double d;
            return n.HasValue(key) && double.TryParse(n.GetValue(key), NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : 0;
        }
    }
}
