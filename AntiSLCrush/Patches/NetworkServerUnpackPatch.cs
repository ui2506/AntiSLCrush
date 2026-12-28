// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using Mirror;
using System;
using System.Runtime.CompilerServices;
using UserSettings.ServerSpecific;
using EncryptedMessageOutside = EncryptedChannelManager.EncryptedMessageOutside;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(NetworkServer), nameof(NetworkServer.UnpackAndInvoke))]
    internal static class NetworkServerUnpackPatch
    {
        private const int MaxReadyDuplicates = 2;
        private const int ReadyWindowMs = 1000;

        [ThreadStatic]
        internal static bool IsReadingClientMessage;

        // Connection IDs can be reused before the next round.
        private static readonly ConditionalWeakTable<NetworkConnectionToClient, ConnectionState> States = new();

        private sealed class ConnectionState
        {
            public readonly MessageLimiter Limiter = new();
            public int WindowStart;
            public int Duplicates;
            public bool Disconnected;
        }

        [HarmonyPatch(typeof(NetworkConnectionToClient), nameof(NetworkConnectionToClient.Disconnect))]
        private static class DisconnectPatch
        {
            private static void Postfix(NetworkConnectionToClient __instance)
            {
                if (__instance.connectionId != 0)
                    States.GetOrCreateValue(__instance).Disconnected = true;
            }
        }

        internal static bool IsDisconnected(NetworkConnectionToClient connection) =>
            States.TryGetValue(connection, out ConnectionState state) && state.Disconnected;

        // Restore the outer handler even when a nested read throws.
        private static void Finalizer(bool __state) => IsReadingClientMessage = __state;

        private static bool Prefix(NetworkConnectionToClient connection, NetworkReader reader, ref bool __result, out bool __state)
        {
            __state = IsReadingClientMessage;
            IsReadingClientMessage = connection.connectionId != 0;

            if (States.TryGetValue(connection, out ConnectionState state) && state.Disconnected)
            {
                // Drain queued messages without invoking their handlers or disconnecting twice.
                __result = true;
                return false;
            }

            if (reader.Remaining < NetworkMessages.IdSize)
                return true;

            ushort id = BitConverter.ToUInt16(reader.buffer.Array, reader.buffer.Offset + reader.Position);

            if (IsReadingClientMessage)
            {
                state ??= States.GetOrCreateValue(connection);
                string reason = state.Limiter.Check(id, reader.Remaining, Environment.TickCount);

                if (reason != null)
                {
                    // A burst can be legitimate. Disconnect only this connection.
                    Main.Log($"[MessageLimiter] {reason}, connectionId={connection.connectionId}.", true);
                    __result = false;
                    return false;
                }

                if (id == NetworkMessageId<ReadyMessage>.Id)
                    return HandleReady(connection, state, ref __result);
            }

            // Reject these required payloads before Mirror catches read errors inside the handler.
            // Only here can we ban the sender and stop the rest of the batch.
            if (id == NetworkMessageId<SSSClientResponse>.Id)
                return CheckPayload<SSSClientResponse>(connection, reader, sizeof(byte) + sizeof(int), ref __result);

            if (id == NetworkMessageId<EncryptedMessageOutside>.Id && NetworkReaderArrayPatch.HasIntLength)
                return CheckPayload<EncryptedMessageOutside>(connection, reader, sizeof(byte), ref __result);

            return true;
        }

        private static bool CheckPayload<T>(NetworkConnectionToClient connection, NetworkReader reader, int prefixSize, ref bool result)
        {
            if (NetworkReaderArrayPatch.HasValidLength(reader, NetworkMessages.IdSize + prefixSize, sizeof(byte), false))
                return true;

            Reject(connection, typeof(T).Name);
            result = false;
            return false;
        }

        internal static void Reject(NetworkConnectionToClient connection, string messageName)
        {
            string ip = connection.address;
            OnMessageReceivedPatch.Ban(ip);
            Main.Log($"[{messageName}] Rejected malformed packet from IP={ip}, connectionId={connection.connectionId}.", true);
        }

        private static bool HandleReady(NetworkConnectionToClient connection, ConnectionState counter, ref bool result)
        {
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
