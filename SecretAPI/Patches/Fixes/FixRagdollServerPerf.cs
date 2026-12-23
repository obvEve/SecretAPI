namespace SecretAPI.Patches.Fixes;

using HarmonyLib;
using PlayerRoles.Ragdolls;
using UnityEngine;

/// <summary>
/// Fix performance relating to server updating ragdoll.
/// </summary>
[HarmonyPatch(typeof(BasicRagdoll), nameof(BasicRagdoll.Start))]
[HarmonyPatchCategory(nameof(SecretAPI))]
internal static class FixRagdollServerPerf
{
    private static void Postfix([HarmonyArgument("__instance")] BasicRagdoll instance)
    {
        foreach (SkinnedMeshRenderer skinnedMeshRenderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            skinnedMeshRenderer.enabled = false;
        }
    }
}