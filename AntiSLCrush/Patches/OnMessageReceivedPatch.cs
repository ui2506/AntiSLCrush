// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using LiteNetLib;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(LiteNetManager), nameof(LiteNetManager.OnMessageReceived))]
    internal static class OnMessageReceivedPatch
    {
        private static readonly ConcurrentDictionary<string, double> BannedIps = [];
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        internal static void Ban(string ip) => BannedIps[ip] = Clock.Elapsed.TotalSeconds + 10f;

        internal static void Ban(IPAddress address) => Ban(address.ToString());

        private static bool Prefix(LiteNetManager __instance, NetPacket packet, IPEndPoint remoteEndPoint)
        {
            if (packet == null || remoteEndPoint?.Address == null)
                return false;

            string ip = remoteEndPoint.Address.ToString();

            if (BannedIps.TryGetValue(ip, out double until))
            {
                if (until > Clock.Elapsed.TotalSeconds)
                {
                    __instance.PoolRecycle(packet);
                    return false;
                }

                BannedIps.TryRemove(ip, out _);
            }

            return true;
        }

        internal static void Clear() => BannedIps.Clear();
    }
}
