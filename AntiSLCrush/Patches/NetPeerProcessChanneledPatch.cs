// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using LiteNetLib;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(NetPeer), nameof(NetPeer.ProcessChanneled))]
    internal static class NetPeerProcessChanneledPatch
    {
        private static bool Prefix(NetPeer __instance, NetPacket packet, System.Array ____channels)
        {
            if (packet == null || __instance.NetManager == null)
                return false;

            if (____channels != null)
                return true;

            // Match LiteNetLib's discard path when the peer has no channel table.
            OnMessageReceivedPatch.Recycle(__instance.NetManager, packet);
            return false;
        }
    }
}
