// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using Mirror;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(NetworkServer), nameof(NetworkServer.BroadcastToConnection))]
    internal static class BroadcastToConnectionPatch
    {
        private static bool Prefix(NetworkConnectionToClient connection, bool __runOriginal)
        {
            if (connection == null)
            {
                Main.Log("[BroadcastToConnectionPatch] Connection is null.");
                return false;
            }

            int removed = connection.observing.RemoveWhere(identity => identity == null);

            if (removed > 0)
                Main.Log($"[BroadcastToConnectionPatch] Removed {removed} invalid network identities.");

            return __runOriginal;
        }
    }
}
