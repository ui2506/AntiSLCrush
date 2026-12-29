// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using LiteNetLib;
using Mirror;
using Mirror.LiteNetLib4Mirror;
using System.Collections.Generic;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(NetworkServer), nameof(NetworkServer.OnTransportData))]
    internal static class OnTransportDataPatch
    {
        private static readonly HashSet<int> Kicked = [];

        private static bool Prefix(int connectionId, out NetworkConnectionToClient __state)
        {
            __state = null;

            if (connectionId == 0)
                return true;

            if (NetworkServer.connections.TryGetValue(connectionId, out __state))
                return !NetworkServerUnpackPatch.IsDisconnected(__state);

            // A queued transport event can outlive its peer.
            if (LiteNetLib4MirrorServer.Peers?.TryGetValue(connectionId, out NetPeer peer) != true || !Kicked.Add(connectionId))
                return false;

            Main.Log($"[OnTransportDataPatch] Unknown connectionId={connectionId}, disconnecting.");

            OnMessageReceivedPatch.Ban(peer.Address);

            Transport.active?.ServerDisconnect(connectionId);
            return false;
        }

        private static void Postfix(NetworkConnectionToClient __state, bool __runOriginal)
        {
            if (!__runOriginal || __state == null || NetworkServer.isLoadingScene || __state.unbatcher.BatchesCount == 0)
                return;

            // A handler can disconnect the client or replace the connection during the batch.
            if (NetworkServerUnpackPatch.IsDisconnected(__state) || !NetworkServer.connections.TryGetValue(__state.connectionId, out NetworkConnectionToClient current) || current != __state)
                return;

            NetworkServerUnpackPatch.Reject(__state, "Batch");
            __state.Disconnect();
        }

        internal static void Clear()
        {
            Kicked.Clear();

            OnMessageReceivedPatch.Clear();
        }
    }
}
