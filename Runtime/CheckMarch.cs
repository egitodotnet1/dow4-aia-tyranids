// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Demeisen.Council.Playback;

namespace Demeisen.Council.Checks;

internal static class CheckMarch
{
    internal static object Run(string root)
    {
        int frames=0,denied=0;
        var selected=new List<string>();
        foreach(var item in Catalog.All())
        {
            var bank=item.BankFor(root);
            bool enabled=March.CanUse(item,bank);
            if(enabled)
            {
                selected.Add(item.Key);
                try {March.CanUse(item with {Unit="other"},bank);throw new Exception("Swapped definition");}
                catch(InvalidDataException){denied++;}
            }
            foreach(int fps in new[]{15,30,60,144})
            {
                var actor=new Controller(bank,item.Stride,-922,enabled);
                var other=new Controller(bank,item.Stride,-922,enabled);
                void Expect(float speed,Intent order,string state)
                {
                    for(int i=0;i<fps;i++)
                    {
                        actor.Tick(1f/fps,speed,order);
                        other.Tick(1f/fps,speed,order);
                        Bank.Check(actor.Current==state && actor.Current==other.Current &&
                            actor.Time==other.Time && actor.Result.SequenceEqual(other.Result),"Selection "+item.Key+"/"+state);
                        Bank.Check(actor.Result.All(v=>float.IsFinite(v.T.LengthSquared()+v.S.LengthSquared()) &&
                            v.S.X>0 && v.S.Y>0 && v.S.Z>0 && MathF.Abs(v.R.LengthSquared()-1)<.0001f),"Interpolated pose");
                        frames++;
                    }
                }
                bool melee=bank.Clips.ContainsKey("Melee");
                string stationary=melee?"Melee":"Idle0";
                string fast=enabled?"MeleeMove":melee?"Melee":"Move";
                Expect(.18f,Intent.Melee,stationary);
                Expect(2f,Intent.Melee,fast);
                Expect(.18f,Intent.Melee,fast);
                Expect(.10f,Intent.Melee,stationary);
                Expect(2f,Intent.None,"Move");
                Expect(2f,Intent.Fire,bank.Clips.ContainsKey("MoveFire")?"MoveFire":
                    bank.Clips.ContainsKey("Attack")?"Attack":"Move");
                Expect(0,Intent.None,"Idle0");
            }
        }
        Bank.Check(selected.Count==7 && denied==selected.Count,"Moving strike coverage");
        return new {frames,selected,denied};
    }
}
