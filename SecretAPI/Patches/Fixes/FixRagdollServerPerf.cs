namespace SecretAPI.Patches.Fixes;

using System.Linq;
using HarmonyLib;
using LabApi.Loader;
using PlayerRoles.Ragdolls;
using UnityEngine;

/// <summary>
/// Fix performance relating to server updating ragdoll.
/// </summary>
[HarmonyPatch(typeof(BasicRagdoll), nameof(BasicRagdoll.Start))]
[HarmonyPatchCategory(nameof(SecretAPI))]
internal static class FixRagdollServerPerf
{
    /// <summary>
    /// Makes sure to not patch if any known plugins that fix this are loaded.
    /// </summary>
    private static bool Prepare() => PluginLoader.Plugins.Keys.All(p => p.Name != "Exiled.Loader");

    private static void Postfix([HarmonyArgument("__instance")] BasicRagdoll instance)
    {
        foreach (SkinnedMeshRenderer skinnedMeshRenderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            skinnedMeshRenderer.enabled = false;
        }
    }
}