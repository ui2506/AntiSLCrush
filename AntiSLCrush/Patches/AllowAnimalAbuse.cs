using HarmonyLib;
using InventorySystem.Items.Autosync;
using Mirror;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(MeleeAutoSync), nameof(MeleeAutoSync.ServerAttack))]
    internal static class AllowAnimalAbuse
    {
        private static bool Prefix(NetworkReader reader, ref MeleeAutoSync.HitResult __result)
        {
            if (reader == null)
                return true;

            __result = MeleeAutoSync.HitResult.Missed;
            int position = reader.Position;

            try
            {
                if (!TrySkipRelativePosition(reader) || reader.Remaining < 17)
                    return false;

                reader.Position += 16;
                int targets = reader.ReadByte();
                for (int i = 0; i < targets; i++)
                {
                    byte idPart;
                    do
                    {
                        if (reader.Remaining < 1)
                            return false;

                        idPart = reader.ReadByte();
                    }
                    while (idPart == byte.MaxValue);

                    if (!TrySkipRelativePosition(reader))
                        return false;
                }

                return true;
            }
            finally
            {
                reader.Position = position;
            }
        }

        private static bool TrySkipRelativePosition(NetworkReader reader)
        {
            if (reader.Remaining < 1)
                return false;

            if (reader.ReadByte() == 0)
                return true;

            if (reader.Remaining < 6)
                return false;

            reader.Position += 6;
            return true;
        }
    }
}
