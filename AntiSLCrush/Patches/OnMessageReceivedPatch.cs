// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using LiteNetLib;
using LiteNetLib.Utils;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(LiteNetManager), "OnMessageReceived")]
    internal static class OnMessageReceivedPatch
    {
        private static readonly Dictionary<IPAddress, float> BannedIps = [];
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        internal static void Ban(string ip)
        {
            if (IPAddress.TryParse(ip, out IPAddress address))
                Ban(address);
        }

        internal static void Ban(IPAddress address)
        {
            lock (BannedIps)
                BannedIps[address] = (float)Clock.Elapsed.TotalSeconds + 1f;
        }

        private static void Prefix(NetPacket packet, IPEndPoint remoteEndPoint)
        {
            lock (BannedIps)
            {
                if (BannedIps.TryGetValue(remoteEndPoint.Address, out float until) && until > Clock.Elapsed.TotalSeconds)
                    packet.Size = 0;
            }
        }

        internal static void Clear()
        {
            lock (BannedIps)
                BannedIps.Clear();
        }
    }
}