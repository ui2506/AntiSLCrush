// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using LiteNetLib;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(LiteNetManager), nameof(LiteNetManager.OnMessageReceived))]
    internal static class OnMessageReceivedPatch
    {
        private const int BanSeconds = 10;
        private const int MaxStatusRequests = 256;

        private static readonly ConcurrentDictionary<IPAddress, double> BannedIps = [];
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        // Both NetPacket and PoolRecycle are internal in the game's assembly.
        internal delegate void PacketRecycler(LiteNetManager manager, NetPacket packet);
        internal static readonly PacketRecycler Recycle = AccessTools.MethodDelegate<PacketRecycler>(AccessTools.Method(typeof(LiteNetManager), nameof(LiteNetManager.PoolRecycle)));

        internal static void Ban(string ip)
        {
            if (IPAddress.TryParse(ip, out IPAddress address))
                Ban(address);
        }

        internal static void Ban(IPAddress address)
        {
            if (address != null)
                BannedIps[address] = Clock.Elapsed.TotalSeconds + BanSeconds;
        }

        private static bool Prefix(LiteNetManager __instance, NetPacket packet, IPEndPoint remoteEndPoint, IDictionary ____challenges)
        {
            if (packet == null || remoteEndPoint?.Address is not IPAddress ip)
                return false;

            if (BannedIps.TryGetValue(ip, out double until))
            {
                if (until > Clock.Elapsed.TotalSeconds)
                {
                    Recycle(__instance, packet);
                    return false;
                }

                // Keep a newer ban if it was extended by the main thread.
                ((ICollection<KeyValuePair<IPAddress, double>>)BannedIps).Remove(new(ip, until));
            }

            // LiteNetLib keeps the status request cache on the socket thread.
            if (____challenges?.Count >= MaxStatusRequests)
                ____challenges.Clear();

            return true;
        }

        internal static void Clear() => BannedIps.Clear();
    }
}
