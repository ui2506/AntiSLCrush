// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using InventorySystem.Items.Identifiers;
using Mirror;
using RemoteAdmin;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace AntiSLCrush.Patches
{
    internal static class NetworkReaderArrayPatch
    {
        internal static bool HasIntLength { get; private set; }

        internal static void Apply(Harmony harmony)
        {
            try
            {
                HasIntLength = CheckFormat();

                if (!HasIntLength)
                {
                    Main.Log("[Mirror] Unknown array length format. Skipping fixed header checks.", true);
                    return;
                }
            }
            catch (Exception e)
            {
                HasIntLength = false;
                Main.Log($"[Mirror] Failed to check array format: {e.Message}", true);
                return;
            }

            // Patch the callers. Mono can share generic code between unrelated reference types.
            Type generated = typeof(ReferenceHub).Assembly.GetType("Mirror.GeneratedNetworkCode");
            HarmonyMethod transpiler = new(typeof(NetworkReaderArrayPatch), nameof(Transpiler));

            Patch(typeof(NetworkReaderExtensions), nameof(NetworkReaderExtensions.ReadTexture2D));

            foreach (Type type in new[] { typeof(ushort), typeof(string), typeof(ItemIdentifier), typeof(QueryProcessor.CommandData) })
                Patch(generated, $"_Read_{type.FullName.Replace('+', '/')}[]");

            void Patch(Type type, string name)
            {
                try
                {
                    MethodInfo method = type?.GetMethod(name, AccessTools.allDeclared, null, [typeof(NetworkReader)], null);

                    if (method == null)
                    {
                        Main.Log($"[Mirror] Missing array reader {name}.", true);
                        return;
                    }

                    harmony.Patch(method, transpiler: transpiler);
                }
                catch (Exception e)
                {
                    Main.Log($"[Mirror] Skipped {name}: {e.Message}", true);
                }
            }
        }

        private static bool CheckFormat()
        {
            // Null and empty arrays don't require the game's element writers to be registered yet.
            NetworkWriter writer = new();
            writer.WriteArray<byte>(null);
            writer.WriteArray(Array.Empty<byte>());

            NetworkReader reader = new(writer.ToArraySegment());

            return reader.Remaining == sizeof(int) * 2 && reader.ReadInt() == -1 && reader.ReadInt() == 0;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            CodeMatcher matcher = new CodeMatcher(instructions).MatchStartForward(
                new CodeMatch(i => i.opcode == OpCodes.Call && i.operand is MethodInfo method &&
                    method.DeclaringType == typeof(NetworkReaderExtensions) && method.Name == nameof(NetworkReaderExtensions.ReadArray)));

            int size = matcher.IsValid ? MinimumSize(((MethodInfo)matcher.Operand).ReturnType.GetElementType()) : 0;

            if (size == 0)
            {
                Main.Log($"[Mirror] Incompatible array reader {original}. Skipping length check.", true);
                return matcher.InstructionEnumeration();
            }

            matcher.Insert(
                new CodeInstruction(OpCodes.Dup).MoveLabelsFrom(matcher.Instruction),
                new CodeInstruction(OpCodes.Ldc_I4, size),
                CodeInstruction.Call(typeof(NetworkReaderArrayPatch), nameof(CheckLength)));

            return matcher.InstructionEnumeration();
        }

        private static int MinimumSize(Type type)
        {
            if (type == typeof(ushort) || type == typeof(string))
                return sizeof(ushort);

            if (type == typeof(Color32))
                return sizeof(uint);

            if (type == typeof(ItemIdentifier))
                return sizeof(int) + sizeof(ushort);

            // Three string headers, the usage array length and the hidden flag.
            if (type == typeof(QueryProcessor.CommandData))
                return sizeof(ushort) * 3 + sizeof(int) + sizeof(bool);

            return 0;
        }

        private static void CheckLength(NetworkReader reader, int size)
        {
            if (!HasValidLength(reader, 0, size, true))
                throw new EndOfStreamException($"Invalid array length with {reader.Remaining} bytes remaining.");
        }

        internal static bool HasValidLength(NetworkReader reader, int offset, int size, bool allowNull)
        {
            int available = reader.Remaining - offset - sizeof(int);

            if (available < 0)
                return false;

            int count = BitConverter.ToInt32(reader.buffer.Array, reader.buffer.Offset + reader.Position + offset);

            if (count == -1)
                return allowNull;

            return NetworkReaderByteArrayPatch.Fits(count, available / size);
        }
    }
}
