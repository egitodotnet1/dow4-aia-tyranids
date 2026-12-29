// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
using System;

namespace Demeisen.Council.Playback;

internal enum Intent { None, Fire, Melee, Build }

internal sealed class Controller
{
    readonly Bank bank;
    readonly Local[] outgoing, first;
    readonly float stride;
    readonly bool walkingStrike;
    readonly string[] idleChoices;
    int sequence;
    string name;
    float at, blend, quiet;
    bool moving;
    public readonly Local[] Result;
    public string Current=>name;
    public float Time=>at;

    public Controller(Bank bank,float stride,int seed,bool movingStrike=false)
    {
        this.bank=bank;
        walkingStrike=movingStrike;
        Bank.Check(stride>=0 && float.IsFinite(stride),"Motion scale");
        this.stride=stride;
        Result=new Local[bank.Parent.Length];
        outgoing=new Local[Result.Length];
        first=new Local[Result.Length];
        idleChoices=bank.Clips.ContainsKey("Idle1") && bank.Clips.ContainsKey("Idle2")
            ? new[]{"Idle0","Idle1","Idle0","Idle2"} : new[]{"Idle0"};
        sequence=(int)((uint)seed%4);
        name="Idle0";
        var take=bank.Clips[name];
        at=take.Seconds*((uint)seed%977)/977f;
        take.Sample(0,first);
        Draw(take);
    }
    void Switch(string desired)
    {
        if(desired==name)return;
        Array.Copy(Result,outgoing,Result.Length);
        name=desired;at=0;blend=0.115f;
        bank.Clips[name].Sample(0,first);
    }
    static float Ease(float x)=>x*x*(3-2*x);
    void Draw(Take take)
    {
        take.Sample(at,Result);
        // A few donors have mismatched start/end poses. Close the seam before wrapping the clock.
        float width=MathF.Min(take.Seconds*.10f,name=="Move"?.052f:.135f);
        if(at>take.Seconds-width)
        {
            float f=Ease(Math.Clamp((at-take.Seconds+width)/width,0,1));
            for(int i=0;i<Result.Length;i++)Result[i]=Local.Blend(Result[i],first[i],f);
        }
        if(blend>0)
        {
            float f=Ease(1-blend/.115f);
            for(int i=0;i<Result.Length;i++)Result[i]=Local.Blend(outgoing[i],Result[i],f);
        }
    }
    public void Tick(float delta,float speed,Intent intent)
    {
        Bank.Check(delta>0 && float.IsFinite(delta) && speed>=0 && float.IsFinite(speed),"Movement input");
        delta=Math.Min(.25f,delta);
        moving=speed>(moving?.12f:.24f);
        string activity=intent switch {
            Intent.Build when !moving && bank.Clips.ContainsKey("Build")=>"Build",
            Intent.Fire when moving && bank.Clips.ContainsKey("MoveFire")=>"MoveFire",
            Intent.Fire when bank.Clips.ContainsKey("Attack")=>"Attack",
            Intent.Melee when moving && walkingStrike && bank.Clips.ContainsKey("MeleeMove")=>"MeleeMove",
            Intent.Melee when bank.Clips.ContainsKey("Melee")=>"Melee",
            _=>null
        };
        string desired;
        if(activity!=null) {desired=activity;quiet=0;}
        else if(moving) {desired="Move";quiet=0;}
        else
        {
            quiet+=delta;
            desired=name.StartsWith("Idle",StringComparison.Ordinal)?name:"Idle0";
            if(quiet>=4 && at+delta>=bank.Clips[desired].Seconds)
            {
                desired=idleChoices[sequence++%idleChoices.Length];
                quiet=0;
            }
        }
        Switch(desired);
        Take take=bank.Clips[name];
        bool walking=name is "Move" or "MoveFire" or "MeleeMove";
        float rate=walking && stride>.001f ? Math.Clamp(speed*take.Seconds/stride,.45f,2.1f) : 1f;
        at=(at+delta*rate)%take.Seconds;
        blend=Math.Max(0,blend-delta);
        Draw(take);
    }
}
