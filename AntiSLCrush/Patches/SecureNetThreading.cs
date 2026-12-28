// This file contains code derived from:
// https://github.com/I-WAS-FUTURE/AntiDDoS
//
// Original code copyright belongs to its original author(s).
// Modified by ui_2506.
//
// The original code remains subject to the license of the
// I-WAS-FUTURE/AntiDDoS repository.

using HarmonyLib;
using Mirror;
using System;
using System.Linq;

namespace AntiSLCrush.Patches
{
    internal static class SecureNetThreading
    {
        [HarmonyPatch(typeof(NetworkWriterPool))]
        private static class WriterPoolPatch
        {
            [HarmonyPrefix, HarmonyPatch(nameof(NetworkWriterPool.Get))]
            private static void Get() => IsThreadSafe("NetworkWriterPool.Get");

            [HarmonyPrefix, HarmonyPatch(nameof(NetworkWriterPool.Return))]
            private static void Return() => IsThreadSafe("NetworkWriterPool.Return");
        }

        [HarmonyPatch(typeof(NetworkConnection), nameof(NetworkConnection.Send), new[] { typeof(ArraySegment<byte>), typeof(int) })]
        private static class NetworkConnectionSend
        {
            private static bool Prefix() => IsThreadSafe("NetworkConnection.Send");
        }

        private static bool IsThreadSafe(string methodName)
        {
            if (UnityEngine.Object.CurrentThreadIsMainThread())
                return true;

            string cleanStack = string.Join("\n", Environment.StackTrace.
                Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(line => !line.Contains(nameof(SecureNetThreading)) && !line.Contains("System.Environment")));

            Logger.Error($"\n[CRITICAL THREAD VIOLATION] Detected access to {methodName} from background thread!\n" +
                         $"This causes local NetworkClient crash.\n" +
                         $"STACK TRACE:\n{cleanStack}\n");

            return false;
        }
    }
}
