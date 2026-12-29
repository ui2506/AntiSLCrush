// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using Mirror;
using NorthwoodLib.Pools;
using System.Collections.Generic;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(NetworkServer), nameof(NetworkServer.SpawnObserversForConnection))]
    internal static class SpawnObserversForConnectionPatch
    {
        private static bool Prefix(NetworkConnectionToClient conn)
        {
            if (conn == null)
                return false;

            if (!conn.isReady)
                return true;

            List<uint> forRemove = null;

            // Mirror already skips inactive objects and applies the visibility rules.
            foreach (var item in NetworkServer.spawned)
            {
                if (item.Value != null && item.Value.gameObject != null)
                    continue;

                forRemove ??= ListPool<uint>.Shared.Rent();
                forRemove.Add(item.Key);
            }

            if (forRemove != null)
            {
                foreach (uint item in forRemove)
                    NetworkServer.spawned.Remove(item);

                int count = forRemove.Count;
                ListPool<uint>.Shared.Return(forRemove);
                Main.Log($"[SpawnObserversForConnection] Removed {count} invalid network identities.");
            }

            return true;
        }
    }
}
