#if DEBUG

namespace SecretAPI.Debugging;

using System.Collections.Generic;
using System.IO;

using LabApi.Events.Handlers;
using Mirror;
using SecretAPI.Attributes;
using UnityEngine;

/// <summary>
/// Debugs base-game prefabs by logging information about them.
/// </summary>
internal static class PrefabDebugger
{
    /// <summary>
    /// Loads the prefab debugging.
    /// </summary>
    [CallOnLoad]
    internal static void Load()
    {
        ServerEvents.WaitingForPlayers += OnWaiting;
    }

    private static void OnWaiting()
    {
        List<string> logTexts = new();
        foreach (KeyValuePair<uint, GameObject> pair in NetworkClient.prefabs)
        {
            string txt = $"Prefab Key ({pair.Key}) - Value ({pair.Value.name})";
            logTexts.Add(txt);
        }

        File.WriteAllLines(Path.Combine(SecretApi.ConfigDirectory.FullName, "debug_prefabs.txt"), logTexts);
    }
}

#endif