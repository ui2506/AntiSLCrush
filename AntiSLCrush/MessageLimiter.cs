// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// Adapted from ClodeAntiSLCrush 05fa4c1.

using InventorySystem.Items.Autosync;
using Mirror;
using PlayerRoles.FirstPersonControl.NetworkMessages;
using PlayerRoles.Subroutines;
using System;
using System.Collections.Generic;
using UserSettings.ServerSpecific;

namespace AntiSLCrush
{
    internal sealed class MessageLimiter
    {
        private const int MaxCommandSize = 1024;
        private const int MaxHeaderSize = 16;

        private readonly Dictionary<ushort, Bucket> _buckets = [];

        private sealed class Bucket
        {
            public double Tokens;
            public int LastUpdate;
        }

        internal string Check(ushort id, int size, int now)
        {
            bool subroutine = id == NetworkMessageId<SubroutineMessage>.Id;

            if (size > MaxCommandSize + MaxHeaderSize && (subroutine || id == NetworkMessageId<AutosyncMessage>.Id))
                return $"Command is too large, size={size}";

            bool everyFrame = subroutine || id == NetworkMessageId<FpcFromClientMessage>.Id || id == NetworkMessageId<SSSClientResponse>.Id;
            int rate = everyFrame ? 1000 : 300;
            int burst = everyFrame ? 5000 : 2000;

            if (!_buckets.TryGetValue(id, out Bucket bucket))
            {
                _buckets.Add(id, new Bucket { Tokens = burst - 1, LastUpdate = now });
                return null;
            }

            uint elapsed = unchecked((uint)(now - bucket.LastUpdate));
            bucket.LastUpdate = now;
            bucket.Tokens = Math.Min(burst, bucket.Tokens + elapsed * (rate / 1000d));

            if (bucket.Tokens < 1)
                return $"Too many messages, id={id}";

            bucket.Tokens--;
            return null;
        }
    }
}
