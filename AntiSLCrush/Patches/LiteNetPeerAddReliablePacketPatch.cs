// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using LiteNetLib;
using System.Collections;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(LiteNetPeer), nameof(LiteNetPeer.AddReliablePacket))]
    internal static class LiteNetPeerAddReliablePacketPatch
    {
        private const int MaxFragments = 1024;
        private const int MaxIncompleteMessages = 32;

        private static bool Prefix(LiteNetPeer __instance, NetPacket p, IDictionary ____holdedFragments)
        {
            if (!p.IsFragmented)
                return true;

            // At capacity, existing messages must still be able to finish.
            if (p.FragmentsTotal <= MaxFragments && (____holdedFragments.Count < MaxIncompleteMessages || ____holdedFragments.Contains(p.FragmentId)))
                return true;

            // Only close this peer. Other players may share its IP address.
            OnMessageReceivedPatch.Recycle(__instance.NetManager, p);

            __instance.NetManager.DisconnectPeerForce(__instance);

            return false;
        }
    }
}
