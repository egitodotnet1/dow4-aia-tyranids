// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
namespace Demeisen.Council.Playback;

internal static class March
{
    // Selecting a moving strike affects the display clock only. Orders and damage remain with the host.
    internal static bool CanUse(Item item,Bank bank)
    {
        string expected=item.Key switch {
            "Wraithlord"=>"unit_eld_wraithlord",
            "DarkReaper"=>"unit_eld_dark_reapers",
            "FireDragon"=>"unit_eld_fire_dragons",
            "Farseer"=>"unit_eld_farseer",
            "Autarch"=>"unit_eld_autarch",
            "Ravener"=>"unit_tyr_ravener",
            "Zoanthrope"=>"unit_tyr_zoanthropes",
            _=>null
        };
        if(expected==null)return false;
        Bank.Check(expected==item.Unit && bank.Clips.ContainsKey("MeleeMove") && bank.Clips.ContainsKey("Melee"),
            "Missing moving strike for "+item.Key);
        return true;
    }
}
