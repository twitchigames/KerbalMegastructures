using System;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// The launch sequence's sounds: klaxon, doors and capacitors charging while the hall opens, then the banks dumping,
    /// the linear motor howling up in pitch with speed, and a clank at the rim. Each sound has its own object, never the
    /// ship's own, because KSP reuses whatever AudioSource it finds on a vessel for its launch sounds.
    /// </summary>
    public class RailSounds
    {
        const string Path = "Megastructures/Sounds/";
        GameObject hallSpot, shipSpot;
        AudioSource klaxon, doors, charge, dump, motor, release;
        bool armed, fired, broken, paused;
        double topSpeed = 1; float fade;

        static float Volume
        {
            get
            {
                try { return Convert.ToSingle(Late.GetStatic(typeof(GameSettings), "SHIP_VOLUME")); }
                catch (Exception) { return 1; }
            }
        }

        static AudioSource Make(GameObject on, string clip, bool loop, float near)
        {
            AudioClip c = GameDatabase.Instance.GetAudioClip(Path + clip);
            if (c == null) throw new InvalidOperationException("Sound missing: " + clip);
            AudioSource s = on.AddComponent<AudioSource>();
            s.clip = c; s.loop = loop; s.playOnAwake = false;
            s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = near; s.maxDistance = near * 25; s.dopplerLevel = 0;
            return s;
        }

        void Build(Transform hall)
        {
            hallSpot = new GameObject("MegaHallSounds"); hallSpot.transform.SetParent(hall); hallSpot.transform.localPosition = new Vector3(0, 9, 40);
            shipSpot = new GameObject("MegaRailSounds");
            klaxon = Make(hallSpot, "klaxon", true, 40); doors = Make(hallSpot, "doors", false, 30); charge = Make(hallSpot, "charge", false, 30);
            dump = Make(shipSpot, "dump", false, 30); motor = Make(shipSpot, "motor", true, 40); release = Make(shipSpot, "release", false, 40);
        }

        /// <summary>Called each frame by the station. ship is null when nothing is on the sled.</summary>
        public void Tick(Transform hall, RailRide ride, Vector3d shipAt)
        {
            if (broken || hall == null) return;
            try { Step(hall, ride, shipAt); }
            catch (Exception e) { broken = true; Debug.LogError("[Megastructures] Rail sounds switched off."); Debug.LogException(e); Stop(); }
        }

        void Step(Transform hall, RailRide ride, Vector3d shipAt)
        {
            if (hallSpot == null) Build(hall);
            float v = Volume;
            bool pause = Time.timeScale == 0;        // the game is paused
            if (pause != paused)
            {
                paused = pause;
                foreach (AudioSource s in new[] { klaxon, doors, charge, dump, motor, release }) { if (pause) s.Pause(); else s.UnPause(); }
            }
            if (pause) return;

            bool nowArmed = ride != null && ride.armed, nowFired = ride != null && ride.fired;
            if (nowArmed && !armed)
            {
                topSpeed = Math.Max(1, ride.speed);
                klaxon.volume = 0.7f * v; klaxon.Play(); doors.volume = 0.6f * v; doors.Play(); charge.volume = 0.55f * v; charge.Play();
            }
            if (ride != null) shipSpot.transform.position = shipAt;
            if (nowFired && !fired) { dump.volume = v; dump.Play(); fade = 0; motor.volume = 0; motor.pitch = 0.5f; motor.Play(); }
            if (nowFired)
            {
                double f = Math.Max(0, Math.Min(1, ride.now / topSpeed));
                motor.pitch = (float)(0.5 + 1.6 * f);
                fade = Math.Min(1, fade + Time.deltaTime * 3);
                motor.volume = fade * (float)(0.45 + 0.4 * f) * v;
                if (klaxon.isPlaying && f > 0.15) klaxon.Stop();
            }
            if (fired && ride == null) { motor.Stop(); release.volume = 0.9f * v; release.Play(); }       // off the end
            if (armed && ride == null && !fired) { klaxon.Stop(); charge.Stop(); }                          // unloaded instead
            armed = nowArmed; fired = nowFired;
        }

        public void Stop()
        {
            if (hallSpot != null) UnityEngine.Object.Destroy(hallSpot);
            if (shipSpot != null) UnityEngine.Object.Destroy(shipSpot);
            hallSpot = shipSpot = null;
        }
    }
}
