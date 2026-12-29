// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using System.Collections.Generic;
using Demeisen.Council.Playback;

namespace Demeisen.Council.Checks;

static class MotionTrial
{
    static int passed,failedCases;
    static void Test(bool ok,string reason)
    {
        if(!ok) throw new InvalidDataException(reason);
        passed++;
    }
    static void Refuses(Action attempt,string what)
    {
        try { attempt(); }
        catch(InvalidDataException) { failedCases++;return; }
        catch(EndOfStreamException) { failedCases++;return; }
        throw new InvalidDataException("Should reject "+what);
    }
    static float PoseDelta(Local[] a, Local[] b, Bank bank)
    {
        var x=new Matrix4x4[a.Length];
        var y=new Matrix4x4[a.Length];
        float distance=0;
        for(int j=0;j<x.Length;j++)
        {
            int up=bank.Parent[j];
            x[j]=a[j].Matrix();y[j]=b[j].Matrix();
            if(up>=0){x[j]*=x[up];y[j]*=y[up];}
            distance=Math.Max(distance,Vector3.Distance(x[j].Translation,y[j].Translation));
        }
        return distance;
    }
    static object Loop(Bank bank,Item item,Intent intent,bool moving,string target)
    {
        var clock=new Controller(bank,item.Stride,34);
        float speed=moving && item.Stride>.001f ? item.Stride/bank.Clips[target].Seconds : moving?2:0;
        clock.Tick(.01f,speed,intent);
        Test(clock.Current==target,"Enter "+target);
        var take=bank.Clips[target];
        float seconds=take.Seconds;
        var a=new Local[bank.Parent.Length];
        var b=new Local[a.Length];
        take.Sample(0,a);
        take.Sample(seconds,b);
        float gap=PoseDelta(a,b,bank);
        float nearEnd=seconds-.0001f;
        while(nearEnd-clock.Time>.17f)clock.Tick(.15f,speed,intent);
        clock.Tick(nearEnd-clock.Time,speed,intent);
        Array.Copy(clock.Result,b,b.Length);
        clock.Tick(.0002f,speed,intent);
        Test(clock.Time<.0003f && clock.Current==target,"Did not cross animation boundary");
        float bridged=PoseDelta(b,clock.Result,bank);
        Test(bridged<.025f,"Discontinuous motion "+target+" "+bridged);
        return new {target,sourceJointGap=gap,crossingJointStep=bridged};
    }
    static object CheckActor(Item item,string root)
    {
        item.Verify(root);
        var bank=item.BankFor(root);
        byte[] stream=File.ReadAllBytes(item.PathOf(root,"Clips.pose"));
        byte[] copy=(byte[])stream.Clone();
        copy[0]^=32;
        Refuses(()=>new Bank(copy),"magic");
        Refuses(()=>new Bank(stream[..^1]),"truncation");
        Refuses(()=>new Bank(stream.Concat(new byte[]{0}).ToArray()),"trailing byte");
        byte[] topology=(byte[])stream.Clone();
        Array.Clear(topology,8,4);
        Refuses(()=>new Bank(topology),"root parent");
        Refuses(()=>new Controller(bank,float.NaN,0),"stride");
        Refuses(()=>new Controller(bank,-1,0),"negative stride");
        Refuses(()=>item.PathOf(root,"../../../../escaped"),"path traversal");
        var c=new Controller(bank,item.Stride,77);
        Refuses(()=>c.Tick(.016f,float.PositiveInfinity,Intent.None),"speed");
        Refuses(()=>c.Tick(float.NaN,1,Intent.None),"delta");
        Refuses(()=>c.Tick(0,1,Intent.Fire),"paused frame");
        Refuses(()=>bank.Clips["Move"].Sample(-.01f,c.Result),"negative time");
        int checks=0;
        var visited=new HashSet<string>(StringComparer.Ordinal);
        foreach(int fps in new[]{15,30,60,144})
        {
            var one=new Controller(bank,item.Stride,fps);
            var two=new Controller(bank,item.Stride,fps);
            for(int k=0;k<fps*24;k++)
            {
                float seconds=(float)k/fps;
                float speed=seconds is >=3 and <8 or >=10 and <14?3:0;
                var intent=seconds is >=8 and <13 ? Intent.Fire : seconds is >=15 and <19 ? Intent.Melee
                    : seconds is >=19 and <22 ? Intent.Build : Intent.None;
                one.Tick(1f/fps,speed,intent);
                two.Tick(1f/fps,speed,intent);
                Test(one.Current==two.Current && one.Time==two.Time && one.Result.SequenceEqual(two.Result),"Repeatability");
                Test(one.Result.All(v=>float.IsFinite(v.T.LengthSquared()+v.S.LengthSquared())
                    && v.S.X>0 && v.S.Y>0 && v.S.Z>0 && MathF.Abs(v.R.LengthSquared()-1)<.0001f),"TRS");
                visited.Add(one.Current);checks++;
            }
            Test(one.Current.StartsWith("Idle",StringComparison.Ordinal),"Return to idle");
        }
        Test(visited.Contains("Move") && visited.Contains("Idle0"),"Basic movement");
        Test(visited.Contains("Build")==bank.Clips.ContainsKey("Build"),"Construction pose only for builders");
        var worker=new Controller(bank,item.Stride,1);
        worker.Tick(.016f,2,Intent.Build);
        Test(worker.Current=="Move","Builder should approach before building");
        var loops=new List<object>{Loop(bank,item,Intent.None,true,"Move")};
        if(bank.Clips.ContainsKey("Build"))loops.Add(Loop(bank,item,Intent.Build,false,"Build"));
        foreach(string mode in new[]{"Melee","Attack","MoveFire"})
        {
            if(!bank.Clips.ContainsKey(mode))continue;
            Test(visited.Contains(mode),"No "+mode+" for "+item.Key);
            loops.Add(Loop(bank,item,mode=="Melee"?Intent.Melee:Intent.Fire,mode=="MoveFire",mode));
            if(mode=="MoveFire" && item.Stride>0)
            {
                foreach(float velocity in new[]{1f,4f})
                {
                    var gait=new Controller(bank,item.Stride,2);
                    gait.Tick(.05f,velocity,Intent.Fire);
                    float expected=.05f*Math.Clamp(velocity*bank.Clips[mode].Seconds/item.Stride,.45f,2.1f);
                    Test(gait.Current==mode && Math.Abs(gait.Time-expected)<.00001f,"Fire while moving");
                }
            }
        }
        return new {item.Unit,item.Key,checkedSteps=checks,states=visited.OrderBy(k=>k),loops};
    }
    public static void Main(string[] args)
    {
        var file=System.Reflection.AssemblyName.GetAssemblyName(Path.Combine(args[0],"AIA.Council","AIA.Council.dll"));
        Test(file.Name=="AIA.Council","Plugin assembly identity");
        Test(typeof(MotionTrial).Assembly.GetName().Name=="Council.MotionTrial","Trial assembly identity");
        var actors=Catalog.All().Select(item=>CheckActor(item,args[0])).ToArray();
        var result=new {march=CheckMarch.Run(args[0]),armament=SurfaceTrial.Run(args[0]),actors,passed,expectedFailures=failedCases,scope="Offline C# playback against shipped mesh companion inputs, no Unity load"};
        File.WriteAllText(args[1],JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true})+Environment.NewLine);
        Console.WriteLine("Playback assertions "+passed+", malformed inputs rejected "+failedCases);
    }
}
