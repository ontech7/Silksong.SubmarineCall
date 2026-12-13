using System;
using GlobalEnums;

namespace SubmarineCall
{
    internal static class Islands
    {
        public const string ArrivalGate = "door_fastTravelExit";
        private const string PierScene = "Bay_01";

        private static bool _gateMapErrorLogged;

        public static bool IsOnIsland()
        {
            var gm = GameManager.instance;
            if (gm == null || gm.sm == null) return false;

            switch (gm.sm.mapZone)
            {
                case MapZone.KELP_FOREST:
                case MapZone.BAY_FORT:
                case MapZone.UNDERSEA:
                    return true;
                default:
                    return gm.GetSceneNameString() == PierScene;
            }
        }

        public static bool TryGetSubmarineScene(out string scene)
        {
            scene = null;
            var pd = PlayerData.instance;
            if (pd == null || !pd.UnlockedBaySubmersible) return false;

            var candidate = FastTravelScenes.GetSceneName(pd.BaySubmersibleLocation);
            if (!SceneHasGate(candidate, ArrivalGate)) return false;

            scene = candidate;
            return true;
        }

        private static bool SceneHasGate(string scene, string gate)
        {
            if (string.IsNullOrEmpty(scene)) return false;
            try
            {
                var map = SceneTeleportMap.GetTeleportMap();
                return map != null
                    && map.TryGetValue(scene, out var info)
                    && info.TransitionGates != null
                    && info.TransitionGates.Contains(gate);
            }
            catch (Exception e)
            {
                if (!_gateMapErrorLogged)
                {
                    _gateMapErrorLogged = true;
                    Plugin.Log.LogError($"Could not read the scene gate map, the call stays vanilla: {e}");
                }
                return false;
            }
        }
    }
}
