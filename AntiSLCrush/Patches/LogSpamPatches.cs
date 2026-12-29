// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// Special thanks to rysik5318 for helping with the search and creation.

using HarmonyLib;
using LiteNetLib;
using Mirror;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch]
    internal static class CommandLogPatch
    {
        private static readonly LogLimiter Limiter = new();
        private static bool CanLog => !NetworkServerUnpackPatch.IsReadingClientMessage || Limiter.Allow();

        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(NetworkServer), nameof(NetworkServer.OnCommandMessage));
            yield return AccessTools.Method(typeof(NetworkIdentity), nameof(NetworkIdentity.HandleRemoteCall));
        }

        // Leave command dispatch and authority checks to Mirror.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            return instructions
                .MethodReplacer(((Action<object>)Debug.LogWarning).Method, ((Action<object>)LogWarning).Method)
                .MethodReplacer(((Action<object>)Debug.LogError).Method, ((Action<object>)LogError).Method);
        }

        private static void LogWarning(object message)
        {
            if (CanLog)
                Debug.LogWarning(message);
        }

        private static void LogError(object message)
        {
            if (CanLog)
                Debug.LogError(message);
        }
    }

    [HarmonyPatch(typeof(NetworkManager), nameof(NetworkManager.OnServerAddPlayerInternal))]
    internal static class AddPlayerLogPatch
    {
        private static readonly LogLimiter Limiter = new();

        private static bool Prefix(NetworkConnectionToClient conn) => conn.identity == null || Limiter.Allow();
    }

    [HarmonyPatch(typeof(NetDebug), nameof(NetDebug.WriteError))]
    internal static class NetDebugLogPatch
    {
        private static readonly LogLimiter Limiter = new();

        private static bool Prefix() => Limiter.Allow();
    }
}
