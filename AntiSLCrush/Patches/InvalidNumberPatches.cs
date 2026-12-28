// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// Adapted from ClodeAntiSLCrush 05fa4c1.

using HarmonyLib;
using Mirror;
using UnityEngine;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(NetworkReaderExtensions))]
    internal static class InvalidNumberPatches
    {
        private static void Fix(ref float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                value = 0;
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadFloat))]
        private static void ReadFloat(ref float __result)
        {
            if (NetworkServerUnpackPatch.IsReadingClientMessage)
                Fix(ref __result);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadDouble))]
        private static void ReadDouble(ref double __result)
        {
            if (NetworkServerUnpackPatch.IsReadingClientMessage && (double.IsNaN(__result) || double.IsInfinity(__result)))
                __result = 0;
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadVector2))]
        private static void ReadVector2(ref Vector2 __result)
        {
            if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                return;

            Fix(ref __result.x);
            Fix(ref __result.y);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadVector3))]
        private static void ReadVector3(ref Vector3 __result)
        {
            if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                return;

            Fix(ref __result.x);
            Fix(ref __result.y);
            Fix(ref __result.z);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadVector4))]
        private static void ReadVector4(ref Vector4 __result)
        {
            if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                return;

            Fix(ref __result.x);
            Fix(ref __result.y);
            Fix(ref __result.z);
            Fix(ref __result.w);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadQuaternion))]
        private static void ReadQuaternion(ref Quaternion __result)
        {
            if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                return;

            float length = Quaternion.Dot(__result, __result);

            if (float.IsNaN(length) || float.IsInfinity(length) || length < 0.0001f)
                __result = Quaternion.identity;
        }
    }
}
