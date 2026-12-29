// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using LiteNetLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(LiteNetPeer), nameof(LiteNetPeer.ProcessPacket))]
    internal static class LiteNetPeerProcessPacketPatch
    {
        private const byte PacketPropertyMask = 0x1F;
        private static readonly LogLimiter Limiter = new();

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            ParameterInfo[] args = original.GetParameters();
            Type packet = args.Length == 1 ? args[0].ParameterType : null;
            FieldInfo data = packet?.GetField(nameof(NetPacket.RawData));
            FieldInfo size = packet?.GetField(nameof(NetPacket.Size));
            MethodInfo read = AccessTools.Method(typeof(BitConverter), nameof(BitConverter.ToUInt16), [typeof(byte[]), typeof(int)]);

            // Only replace the length read in the merged-packet loop with its zero-length exit.
            CodeMatcher matcher = new CodeMatcher(instructions).MatchStartForward(
                new CodeMatch(OpCodes.Ldarg_1),
                new CodeMatch(OpCodes.Ldfld, data),
                new CodeMatch(i => i.IsLdloc()),
                new CodeMatch(i => i.Calls(read)),
                new CodeMatch(i => i.IsStloc()),
                new CodeMatch(i => i.IsLdloc()),
                new CodeMatch(i => i.opcode == OpCodes.Brfalse || i.opcode == OpCodes.Brfalse_S));

            if (!matcher.IsValid || data?.FieldType != typeof(byte[]) || size?.FieldType != typeof(int) || matcher.InstructionAt(4).LocalIndex() != matcher.InstructionAt(5).LocalIndex())
            {
                Main.Log("[LiteNetLib] Incompatible ProcessPacket method. Skipping merged packet guard.", true);
                return matcher.InstructionEnumeration();
            }

            matcher.Advance(3);
            matcher.Operand = AccessTools.Method(typeof(LiteNetPeerProcessPacketPatch), nameof(ReadLength));
            matcher.Insert(new CodeInstruction(OpCodes.Ldarg_1), new CodeInstruction(OpCodes.Ldfld, size), new CodeInstruction(OpCodes.Ldarg_0));
            return matcher.InstructionEnumeration();
        }

        private static ushort ReadLength(byte[] data, int offset, int size, LiteNetPeer peer)
        {
            bool nested = false;

            // The pooled buffer can be larger than the received datagram.
            // Zero stops processing and lets LiteNetLib recycle the packet normally.
            if ((uint)size <= (uint)data.Length && offset >= 0 && size - offset >= sizeof(ushort))
            {
                ushort length = BitConverter.ToUInt16(data, offset);
                offset += sizeof(ushort);

                if (length <= size - offset)
                {
                    nested = length > 0 && (data[offset] & PacketPropertyMask) == (byte)PacketProperty.Merged;

                    if (!nested)
                        return length;
                }
            }

            if (!nested)
                OnMessageReceivedPatch.Ban(peer.Address);

            // This runs on the socket thread. Main.Log accesses Unity's clock.
            if (Limiter.Allow())
                Logger.Error($"[Merged] Rejected {(nested ? "nested" : "malformed")} packet from IP={peer.Address}, size={size}.");

            return 0;
        }
    }
}
