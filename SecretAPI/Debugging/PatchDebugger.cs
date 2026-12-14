#if DEBUG

namespace SecretAPI.Debugging;

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SecretAPI.Attributes;

/// <summary>
/// Ensures all patches are loaded for debug purposes.
/// </summary>
internal static class PatchDebugger
{
    /// <summary>
    /// Loads the debug.
    /// </summary>
    [CallOnLoad(int.MinValue)]
    internal static void Load()
    {
        /*
            Harmony::PatchAll allows patches to occur multiple times, so be careful with trusting it
        */
        MethodBase[] initialPatches = SecretApi.Harmony.GetPatchedMethods().ToArray();
        SecretApi.Harmony.PatchAll(SecretApi.Assembly);

        MethodBase[] newPatching = SecretApi.Harmony.GetPatchedMethods().ToArray();
        int patchCount = 0;
        List<string> patchedMethodNames = new();
        foreach (MethodBase patchedMethod in newPatching)
        {
            patchCount++;
            patchedMethodNames.Add((initialPatches.Contains(patchedMethod) ? string.Empty : "[FORCED] ") + (patchedMethod.IsStatic ? "static " : "instance ") + (patchedMethod.DeclaringType?.FullName ?? "No Type") + $" : {patchedMethod.Name}");
        }

        patchedMethodNames.Insert(0, $"SecretAPI has patched {patchCount} methods:");
        File.WriteAllLines(Path.Combine(SecretApi.ConfigDirectory.FullName, "debug_patches.txt"), patchedMethodNames);
    }
}

#endif