// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// Adapted from ClodeAntiSLCrush 05fa4c1.

using System;

namespace AntiSLCrush
{
    internal sealed class LogLimiter
    {
        private const int MaxPerSecond = 10;
        private readonly object _lock = new();
        private int _windowStart;
        private int _count;

        internal bool Allow()
        {
            lock (_lock)
            {
                int now = Environment.TickCount;

                if (_count == 0 || unchecked((uint)(now - _windowStart)) >= 1000)
                {
                    _windowStart = now;
                    _count = 0;
                }

                if (_count >= MaxPerSecond)
                    return false;

                _count++;
                return true;
            }
        }
    }
}
