namespace SecretAPI.Patches.Fixes;

using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using LabApi.Events.Handlers;
using LabApi.Features.Console;
using LabApi.Loader;
using LightContainmentZoneDecontamination;
using SecretAPI.Extensions;

/// <summary>
/// .
/// </summary>
[HarmonyPatch(typeof(DecontaminationController), nameof(DecontaminationController.UpdateCountdown))]
[HarmonyPatchCategory(nameof(SecretAPI))]
internal static class FixDecontaminationSpam
{
    /// <summary>
    /// Makes sure to not patch if any known plugins that fix this are loaded.
    /// </summary>
    private static bool Prepare() => PluginLoader.Plugins.Keys.All(p => p.Name != "Exiled.Events");

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        CodeMatcher matcher = new CodeMatcher(instructions, generator)
            .MatchStartForward(new CodeMatch(OpCodes.Ldc_I4_1), new CodeMatch(OpCodes.Bne_Un_S));

        if (matcher.IsInvalid)
        {
            Logger.Warn("Failed to match decontamination. Do you have a plugin to fix the event spam? Did NW Fix? | Report this log!");
            return instructions;
        }

        matcher.SetInstructionAndAdvance(new CodeInstruction(OpCodes.Ldc_I4_0))
            .GetFirstLabel(out Label label)
            .SetInstruction(new CodeInstruction(OpCodes.Beq_S, label));

        return matcher.InstructionEnumeration();
    }
}