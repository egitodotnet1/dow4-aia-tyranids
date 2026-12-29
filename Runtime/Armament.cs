// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
using System;

namespace Demeisen.Council.Playback;

internal static class Armament
{
    internal static bool Alternate(Item item,string action)
    {
        if(item.Key!="DireAvenger")return false;
        Bank.Check(item.Unit=="unit_eld_dire_avengers" &&
            item.Digests.ContainsKey(item.Prefix+"/Blade.mkskin"),"Missing reviewed blade");
        return action switch {
            "Idle0" or "Idle1" or "Move" or "MoveFire" or "Attack"=>false,
            "Melee"=>true,
            _=>throw new InvalidOperationException("No reviewed weapon set for "+action)
        };
    }
}
