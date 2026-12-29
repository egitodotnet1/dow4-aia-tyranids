// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Demeisen.Council.Playback;

namespace Demeisen.Council.Checks;

internal static class SurfaceTrial
{
    static void Check(bool ok,string reason)
    {
        if(!ok)throw new InvalidDataException(reason);
    }
    static void Reject<T>(Action action) where T:Exception
    {
        try {action();}
        catch(T){return;}
        throw new InvalidDataException("Should refuse incomplete surface assignment");
    }
    internal static object Run(string root)
    {
        var all=Catalog.All().ToArray();
        var unit=all.Single(m=>m.Key=="DireAvenger");
        var bank=unit.BankFor(root);
        Check(File.Exists(unit.PathOf(root,"Blade.mkskin")) && bank.Clips.ContainsKey("Melee"),"Missing alternate");
        int switches=0,steps=0,neutral=0;
        string[] planned={"Idle0","Move","MoveFire","Attack","Melee","Melee","Attack","Melee","Idle0"};
        foreach(int fps in new[]{15,30,60,144})
        foreach(int seed in new[]{0,59,-10,1551})
        {
            var clock=new Controller(bank,unit.Stride,seed);
            bool old=false;
            foreach(string phase in planned)
            {
                float speed=phase is "Move" or "MoveFire"?2.5f:0;
                var intent=phase=="Melee"?Intent.Melee:phase is "Attack" or "MoveFire"?Intent.Fire:Intent.None;
                for(int i=0;i<fps;i++)
                {
                    clock.Tick(1f/fps,speed,intent);
                    bool blade=Armament.Alternate(unit,clock.Current);
                    Check(clock.Current==phase && blade==(phase=="Melee"),"Visibility during "+phase);
                    if(old!=blade)switches++;
                    old=blade;
                    steps++;
                }
            }
        }
        Check(switches==4*4*4,"Entry, hold and exit count");
        foreach(var actor in all.Where(x=>x.Key!=unit.Key))
        foreach(var phase in actor.BankFor(root).Clips.Keys)
        {
            Check(!Armament.Alternate(actor,phase),"Foreign weapon");
            neutral++;
        }
        var subset=new Dictionary<string,string>(unit.Digests);
        Check(subset.Remove(unit.Prefix+"/Blade.mkskin"),"Missing blade digest");
        Reject<InvalidDataException>(()=>Armament.Alternate(unit with { Digests=subset },"Melee"));
        Reject<InvalidDataException>(()=>Armament.Alternate(unit with { Unit="other" },"Melee"));
        Reject<InvalidOperationException>(()=>Armament.Alternate(unit,"Grenade"));
        return new {steps,switches,neutral,refused=3,scope="Runtime choice only. Renderer calls require Unity."};
    }
}
