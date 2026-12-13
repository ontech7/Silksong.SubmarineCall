using System.Collections.Generic;
using GlobalEnums;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace SubmarineCall
{
    [HarmonyPatch(typeof(NoTeleportRegion), nameof(NoTeleportRegion.GetTeleportBlockedState))]
    internal static class AllowCallOnIslands
    {
        private static readonly AccessTools.FieldRef<List<NoTeleportRegion>> ActiveRegions =
            AccessTools.StaticFieldRefAccess<List<NoTeleportRegion>>(AccessTools.Field(typeof(NoTeleportRegion), "_activeRegions"));

        private static readonly AccessTools.FieldRef<NoTeleportRegion, NoTeleportRegion.TeleportAllowState> RegionState =
            AccessTools.FieldRefAccess<NoTeleportRegion, NoTeleportRegion.TeleportAllowState>("allowState");

        private static readonly AccessTools.FieldRef<NoTeleportRegion, Collider2D> RegionCollider =
            AccessTools.FieldRefAccess<NoTeleportRegion, Collider2D>("collider");

        private static void Postfix(Vector2 pos, ref NoTeleportRegion.TeleportAllowState __result)
        {
            if (__result != NoTeleportRegion.TeleportAllowState.Blocked) return;
            if (!Plugin.Enabled.Value || !Islands.IsOnIsland()) return;
            if (ToolItemManager.ActiveState != ToolsActiveStates.Active) return;
            if (IsInsideBlockedRegion(pos) || IsSceneBlocked()) return;
            if (!Islands.TryGetSubmarineScene(out _)) return;

            __result = NoTeleportRegion.TeleportAllowState.Standard;
        }

        private static bool IsInsideBlockedRegion(Vector2 pos)
        {
            foreach (var region in ActiveRegions())
            {
                if (region == null || RegionState(region) != NoTeleportRegion.TeleportAllowState.Blocked) continue;
                var collider = RegionCollider(region);
                if (collider != null && collider.OverlapPoint(pos)) return true;
            }
            return false;
        }

        private static bool IsSceneBlocked()
        {
            var sm = GameManager.instance.sm;
            return GameManager.IsMemoryScene(sm.mapZone)
                || sm.TeleportAllowState == NoTeleportRegion.TeleportAllowState.Blocked;
        }
    }

    [HarmonyPatch(typeof(GetFastTravelScene), nameof(GetFastTravelScene.OnEnter))]
    internal static class SendCallToSubmarine
    {
        internal static string RedirectedScene { get; private set; }

        private static bool Prefix(GetFastTravelScene __instance)
        {
            if (!IsBeastlingCall(__instance.Fsm)) return true;
            RedirectedScene = null;

            if (!Plugin.Enabled.Value || !Islands.IsOnIsland()) return true;
            if (!Islands.TryGetSubmarineScene(out var scene)) return true;

            RedirectedScene = scene;
            __instance.StoreSceneName.Value = scene;
            __instance.Finish();
            Plugin.Log.LogInfo($"Beastling Call from {GameManager.instance.GetSceneNameString()} redirected to the submarine in {scene}");
            return false;
        }

        internal static bool IsBeastlingCall(Fsm fsm) => fsm?.Name == "Silk Specials";

        internal static void ClearRedirect() => RedirectedScene = null;
    }

    [HarmonyPatch(typeof(StartPreloadingScene), nameof(StartPreloadingScene.OnEnter))]
    internal static class SkipPreloadOfCurrentScene
    {
        private static bool Prefix(StartPreloadingScene __instance)
        {
            if (!SendCallToSubmarine.IsBeastlingCall(__instance.Fsm)) return true;

            var redirected = SendCallToSubmarine.RedirectedScene;
            SendCallToSubmarine.ClearRedirect();
            if (redirected == null || __instance.SceneName?.Value != redirected) return true;
            if (redirected != GameManager.instance.GetSceneNameString()) return true;

            __instance.Finish();
            return false;
        }
    }
}
