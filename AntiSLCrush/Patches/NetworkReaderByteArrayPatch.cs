// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using HarmonyLib;
using Mirror;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch]
    internal static class NetworkReaderByteArrayPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return ((Func<NetworkReader, int, byte[]>)NetworkReaderExtensions.ReadBytes).Method;

            // MonoMod cannot detour this closed generic on the desktop .NET Framework CLR.
            if (AccessTools.IsMonoRuntime || !AccessTools.IsNetFrameworkRuntime)
                yield return ((Func<NetworkReader, byte[]>)NetworkReaderExtensions.ReadArray<byte>).Method;
        }

        internal static bool Fits(int count, int remaining) => count >= 0 && count <= remaining;

        private static int CheckLength(int count, NetworkReader reader)
        {
            if (!Fits(count, reader.Remaining))
                throw new EndOfStreamException($"Cannot read {count} bytes with {reader.Remaining} remaining.");

            return count;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            // Check the decoded count on the stack. Mirror keeps its null handling and allocation limit.
            CodeMatcher matcher = new CodeMatcher(instructions).MatchStartForward(new CodeMatch(OpCodes.Newarr, typeof(byte)));

            if (!matcher.IsValid)
            {
                Main.Log($"[Mirror] No byte array allocation found in {original}. Skipping length check.", true);
                return matcher.InstructionEnumeration();
            }

            matcher.Insert(new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(matcher.Instruction), CodeInstruction.Call(typeof(NetworkReaderByteArrayPatch), nameof(CheckLength)));
            return matcher.InstructionEnumeration();
        }
    }
}
