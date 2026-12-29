// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// Special thanks to rysik5318 for helping with the search and creation.

using InventorySystem.Items.Autosync;
using Mirror;
using PlayerRoles.FirstPersonControl.NetworkMessages;
using PlayerRoles.Subroutines;
using System;
using System.Collections.Generic;
using UserSettings.ServerSpecific;

namespace AntiSLCrush
{
    internal struct MessageLimiter
    {
        private const int MaxCommandSize = 1024 + 16; // Includes the command header.

        private Counter _movement;
        private Counter _subroutines;
        private Counter _settings;
        private Dictionary<ushort, Counter> _messages;

        internal string Check(ushort id, int size, int now)
        {
            if (size > MaxCommandSize && (id == NetworkMessageId<SubroutineMessage>.Id || id == NetworkMessageId<AutosyncMessage>.Id))
                return $"Command is too large, size={size}";

            Counter counter;

            if (id == NetworkMessageId<FpcFromClientMessage>.Id)
            {
                counter = _movement ??= new();
            }
            else if (id == NetworkMessageId<SubroutineMessage>.Id)
            {
                counter = _subroutines ??= new();
            }
            else if (id == NetworkMessageId<SSSClientResponse>.Id)
            {
                counter = _settings ??= new();
            }
            else
            {
                _messages ??= [];

                if (!_messages.TryGetValue(id, out counter))
                {
                    counter = new(rate: 300, burst: 2000);
                    _messages.Add(id, counter);
                }
            }

            return counter.Allow(now) ? null : $"Too many messages, id={id}";
        }

        private sealed class Counter(int rate = 1000, int burst = 5000)
        {
            private const int MessageCost = 1000;
            private int _used;
            private int _lastUpdate;

            public bool Allow(int now)
            {
                // Count in thousandths of a message to keep partial refills exact.
                if (now != _lastUpdate)
                {
                    uint elapsed = unchecked((uint)(now - _lastUpdate));
                    _used = (int)Math.Max(0, _used - (long)elapsed * rate);
                    _lastUpdate = now;
                }

                if (_used + MessageCost > burst * MessageCost)
                    return false;

                _used += MessageCost;
                return true;
            }
        }
    }
}
