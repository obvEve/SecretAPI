namespace SecretAPI.Patches.Features;

using System.Collections.Generic;
using HarmonyLib;
using LabApi.Features.Console;

/// <summary>
/// Removes <see cref="CustomLiteNetLib4MirrorTransport.DelayConnections"/> being set to false early into server load.
/// </summary>
[HarmonyPatch(typeof(ServerInitializer), nameof(ServerInitializer.CreateLobby), MethodType.Enumerator)]
[HarmonyPatchCategory(nameof(SecretAPI))]
internal static class DisableEarlyDelayRemoval
{
    private static bool Prepare() => SecretApi.Config.DisableEarlyDelayRemoval || SecretApi.ForceHarmonyConditionTrue;

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        CodeMatcher matcher = new CodeMatcher(instructions)
            .MatchStartForward(
                CodeMatch.LoadsConstant(0),
                CodeMatch.Calls(AccessTools.PropertySetter(typeof(CustomLiteNetLib4MirrorTransport), nameof(CustomLiteNetLib4MirrorTransport.DelayConnections))));

        if (matcher.IsInvalid)
        {
            Logger.Warn("Failed to find match for Ldc_I4_0 + set_DelayConnections (DelayConnections = false) | Did NW change this?\n Ignore ^ if DEBUG (unless posted more than once)");
            return instructions;
        }

        matcher.RemoveInstructions(2);
        return matcher.InstructionEnumeration();
    }
}
