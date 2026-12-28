// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using Mirror;
using System;
using System.Runtime.CompilerServices;
using UserSettings.ServerSpecific;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(NetworkServer), nameof(NetworkServer.UnpackAndInvoke))]
    internal static class NetworkServerUnpackPatch
    {
        private const int MaxReadyDuplicates = 2;
        private const int ReadyWindowMs = 1000;

        // Only connections that sent a duplicate need a counter. IDs can be reused.
        private static readonly ConditionalWeakTable<NetworkConnectionToClient, ReadyCounter> ReadyCounters = new();

        private sealed class ReadyCounter
        {
            public int WindowStart;
            public int Duplicates;
        }

        private static bool Prefix(NetworkConnectionToClient connection, NetworkReader reader, ref bool __result)
        {
            if (reader.Remaining < sizeof(ushort))
                return true;

            int start = reader.Position;

            ushort id = reader.ReadUShort();

            reader.Position = start;

            if (id == NetworkMessageId<ReadyMessage>.Id && connection.connectionId != 0)
                return HandleReady(connection, ref __result);

            // Header size including the array length (last int).
            int headerSize;
            string messageName;

            if (id == NetworkMessageId<SSSClientResponse>.Id)
            {
                headerSize = sizeof(ushort) + sizeof(byte) + sizeof(int) * 2;
                messageName = nameof(SSSClientResponse);
            }
            else if (id == NetworkMessageId<EncryptedChannelManager.EncryptedMessageOutside>.Id)
            {
                headerSize = sizeof(ushort) + sizeof(byte) + sizeof(int);
                messageName = nameof(EncryptedChannelManager.EncryptedMessageOutside);
            }
            else
            {
                return true;
            }

            // Reject before the array is allocated. OnTransportData disconnects on false.
            if (reader.Remaining >= headerSize)
            {
                reader.Position = start + headerSize - sizeof(int);

                int length = reader.ReadInt();

                bool valid = length >= 0 && length <= reader.Remaining;

                reader.Position = start;

                if (valid)
                    return true;
            }

            string ip = connection.address;

            OnMessageReceivedPatch.Ban(ip);

            Main.Log($"[{messageName}] Rejected malformed packet from IP={ip}, connectionId={connection.connectionId}.", true);

            __result = false;
            return false;
        }

        private static bool HandleReady(NetworkConnectionToClient connection, ref bool result)
        {
            if (!ReadyCounters.TryGetValue(connection, out ReadyCounter counter))
            {
                if (!connection.isReady)
                    return true;

                counter = new ReadyCounter();
                ReadyCounters.Add(connection, counter);
            }

            // Disconnect clears isReady before all queued data has necessarily gone away.
            if (counter.Duplicates > MaxReadyDuplicates)
            {
                result = false;
                return false;
            }

            if (!connection.isReady)
            {
                // A new scene can legitimately require another ready transition.
                counter.Duplicates = 0;
                return true;
            }

            int now = Environment.TickCount;

            if (counter.Duplicates == 0 || unchecked((uint)(now - counter.WindowStart)) >= ReadyWindowMs)
            {
                counter.WindowStart = now;
                counter.Duplicates = 0;
            }

            // Consume isolated duplicates. On failure Mirror disconnects and stops the batch.
            result = ++counter.Duplicates <= MaxReadyDuplicates;

            if (!result)
            {
                string ip = connection.address;
                OnMessageReceivedPatch.Ban(ip);
                Main.Log($"[ReadyMessage] Spam from IP={ip}, connectionId={connection.connectionId}.", true);
            }

            return false;
        }
    }
}
