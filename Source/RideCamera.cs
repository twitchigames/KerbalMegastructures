using System;
using UnityEngine;

namespace Megastructures
{
    /// <summary>
    /// Stops the camera swinging round part way up the rail. In its Auto mode KSP decides, once you are fast enough,
    /// that you are in orbit, and turns the camera to match. During a ride we hold it in Free mode, which keeps
    /// following the ship from the angle the player chose with the ground at the bottom, then hand it back.
    /// </summary>
    public static class RideCamera
    {
        const float HandBack = 10, LowestPitch = 0.12f;     // seconds after leaving the rail; radians above level
        static bool holding, broken;
        static float until;

        static string Mode { get { return Late.Get(FlightCamera.fetch, "mode").ToString(); } }

        static void Set(string name)
        {
            object now = Late.Get(FlightCamera.fetch, "mode"), want = Enum.Parse(now.GetType(), name);
            try { Late.Call(FlightCamera.fetch, "setMode", want); }
            catch (MissingMethodException) { Late.Call(FlightCamera.fetch, "SetMode", want); }
        }

        static float sharpness = float.NaN; static bool noSharpness;

        /// <summary>
        /// KSP's camera eases after the ship rather than sticking to it, which is invisible when the world moves with
        /// the ship. On the crook the ship is on rails and really moving at up to 1,200 m/s, so the camera falls
        /// behind and overshoots the bend. While it rides, the camera sticks to it.
        /// </summary>
        static void Follow(bool tight)
        {
            if (noSharpness) return;
            try
            {
                if (tight && float.IsNaN(sharpness)) { sharpness = Convert.ToSingle(Late.Get(FlightCamera.fetch, "pivotTranslateSharpness")); Late.Set(FlightCamera.fetch, "pivotTranslateSharpness", 1000f); }
                else if (!tight && !float.IsNaN(sharpness)) { Late.Set(FlightCamera.fetch, "pivotTranslateSharpness", sharpness); sharpness = float.NaN; }
            }
            catch (MissingMemberException) { noSharpness = true; Debug.Log("[Megastructures] This KSP's camera has no pivotTranslateSharpness; left as it is."); }
        }

        /// <summary>Called every frame.</summary>
        public static void Tick()
        {
            if (broken || !HighLogic.LoadedSceneIsFlight || FlightCamera.fetch == null) { holding = false; return; }
            try
            {
                bool riding = RailRide.Current != null;
                Follow(riding && RailRide.Current.track != null && RailRide.Current.track.Carried);
                if (riding)
                {
                    until = Time.realtimeSinceStartup + HandBack;
                    if (Mode == "AUTO") { Set("FREE"); holding = true; }       // any other mode is the player's own choice
                    if (holding && Mode == "FREE" && (float)Late.Get(FlightCamera.fetch, "camPitch") < LowestPitch) Late.Set(FlightCamera.fetch, "camPitch", LowestPitch);
                }
                else if (holding && Time.realtimeSinceStartup > until)
                {
                    holding = false;
                    if (Mode == "FREE") Set("AUTO");
                }
            }
            catch (Exception e) { broken = true; Debug.LogError("[Megastructures] Camera control switched off."); Debug.LogException(e); }
        }
    }
}
