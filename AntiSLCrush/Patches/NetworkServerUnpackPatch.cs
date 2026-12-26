using HarmonyLib;
using Mirror;
using UserSettings.ServerSpecific;

namespace AntiSLCrush.Patches
{
    [HarmonyPatch(typeof(NetworkServer), nameof(NetworkServer.UnpackAndInvoke))]
    internal static class NetworkServerUnpackPatch
    {
        private static bool Prefix(NetworkConnectionToClient connection, NetworkReader reader, ref bool __result)
        {
            if (reader.Remaining < sizeof(ushort))
                return true;

            int start = reader.Position;

            ushort id = reader.ReadUShort();

            reader.Position = start;

            if (id != NetworkMessageId<SSSClientResponse>.Id)
                return true;

            // Reject before ReadBytes allocates. OnTransportData disconnects on false.
            const int headerSize = sizeof(ushort) + sizeof(byte) + sizeof(int) * 2;

            if (reader.Remaining >= headerSize)
            {
                reader.Position = start + headerSize - sizeof(int);

                int length = reader.ReadInt();

                bool valid = length >= 0 && length <= reader.Remaining;

                reader.Position = start;

                if (valid)
                    return true;
            }

            Main.Log($"[SSSClientResponsePatch] Rejected malformed packet from IP={connection.address}, connectionId={connection.connectionId}.", true);

            __result = false;
            return false;
        }
    }
}
