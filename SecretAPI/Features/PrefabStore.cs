namespace SecretAPI.Features;

using System;
using System.Collections.Generic;
using System.Linq;
using AdminToys;
using Interactables.Interobjects;
using Mirror;
using UnityEngine;

/// <summary>
/// Handles the storing of a prefab.
/// </summary>
/// <typeparam name="TPrefab">The prefab to use.</typeparam>
/// <remarks>For <see cref="BasicDoor"/> or <see cref="Scp079CameraToy"/> use <see cref="PrefabManager"/>.</remarks>
[Obsolete("Use SpawnablePrefabCache<T>")]
public static class PrefabStore<TPrefab>
    where TPrefab : NetworkBehaviour
{
    /// <summary>
    /// Gets the first prefab found of the specified type.
    /// </summary>
    public static TPrefab Prefab
    {
        get
        {
            if (field)
                return field;

            if (typeof(TPrefab) == typeof(ReferenceHub))
                return field = NetworkManager.singleton.playerPrefab.GetComponent<TPrefab>();

            return field = AllComponentPrefabs.FirstOrDefault()!;
        }
    }

    /// <summary>
    /// Gets every single prefab associated with this component.
    /// </summary>
    /// <remarks>Used to find all of a base type (such as <see cref="BasicDoor"/>).</remarks>
    public static TPrefab[] AllComponentPrefabs
    {
        get
        {
            if (field != null)
                return field;

            List<TPrefab> allPrefabs = new();
            foreach (GameObject gameObject in NetworkClient.prefabs.Values)
            {
                if (gameObject.TryGetComponent(out TPrefab prefab))
                    allPrefabs.Add(prefab);
            }

            return field = allPrefabs.ToArray();
        }
    }
}