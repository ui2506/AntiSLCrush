// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// Special thanks to rysik5318 for helping with the search and creation.

using HarmonyLib;
using Mirror;
using UnityEngine;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(NetworkReaderExtensions))]
    internal static class InvalidNumberPatches
    {
        // NaN also fails the finite range check.
        private static void ResetInvalid(ref float value)
        {
            if (value is not (>= float.MinValue and <= float.MaxValue))
                value = 0f;
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadFloat))]
        private static void ReadFloat(ref float __result)
        {
            if (NetworkServerUnpackPatch.IsReadingClientMessage)
                ResetInvalid(ref __result);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadDouble))]
        private static void ReadDouble(ref double __result)
        {
            if (NetworkServerUnpackPatch.IsReadingClientMessage && __result is not (>= double.MinValue and <= double.MaxValue))
                __result = 0d;
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadVector2))]
        private static void ReadVector2(ref Vector2 __result)
        {
            if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                return;

            ResetInvalid(ref __result.x);
            ResetInvalid(ref __result.y);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadVector3))]
        private static void ReadVector3(ref Vector3 __result)
        {
            if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                return;

            ResetInvalid(ref __result.x);
            ResetInvalid(ref __result.y);
            ResetInvalid(ref __result.z);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadVector4))]
        private static void ReadVector4(ref Vector4 __result)
        {
            if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                return;

            ResetInvalid(ref __result.x);
            ResetInvalid(ref __result.y);
            ResetInvalid(ref __result.z);
            ResetInvalid(ref __result.w);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(NetworkReaderExtensions.ReadQuaternion))]
        private static void ReadQuaternion(ref Quaternion __result)
        {
            if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                return;

            float sqrMagnitude = Quaternion.Dot(__result, __result);

            if (sqrMagnitude is not (>= 0.0001f and <= float.MaxValue))
                __result = Quaternion.identity;
        }
    }
}
