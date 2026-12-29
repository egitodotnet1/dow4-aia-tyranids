// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
using System;
using System.IO;
using System.Collections.Generic;
using System.Numerics;

namespace Demeisen.Council.Playback;

internal readonly record struct Local(Vector3 T, Quaternion R, Vector3 S)
{
    public static Local Blend(Local a,Local b,float u) => new(
        Vector3.Lerp(a.T,b.T,u),Quaternion.Normalize(Quaternion.Slerp(a.R,b.R,u)),Vector3.Lerp(a.S,b.S,u));
    public Matrix4x4 Matrix() =>
        Matrix4x4.CreateScale(S)*Matrix4x4.CreateFromQuaternion(R)*Matrix4x4.CreateTranslation(T);
    public static Local Read(BinaryReader input)
    {
        var p=Bank.Vec(input);
        var q=new Quaternion(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
        var s=Bank.Vec(input);
        Bank.Check(MathF.Abs(q.LengthSquared()-1)<.001f && s.X>0 && s.Y>0 && s.Z>0,"Invalid pose");
        return new Local(p,Quaternion.Normalize(q),s);
    }
    public void Write(BinaryWriter w)
    {
        w.Write(T.X);w.Write(T.Y);w.Write(T.Z);
        w.Write(R.X);w.Write(R.Y);w.Write(R.Z);w.Write(R.W);
        w.Write(S.X);w.Write(S.Y);w.Write(S.Z);
    }
}

internal sealed class Take
{
    public readonly float[] Keys;
    readonly Local[] values;
    readonly int count;
    public float Seconds=>Keys[^1];
    public Take(BinaryReader input,int joints)
    {
        count=joints;
        int frames=input.ReadInt32();
        Bank.Check(frames>=2 && frames<=2048,"Sample count");
        Keys=new float[frames];
        values=new Local[frames*joints];
        for(int i=0;i<frames;i++)
        {
            Keys[i]=input.ReadSingle();
            Bank.Check(i==0 ? Keys[i]==0 : Keys[i]>Keys[i-1] && Keys[i]<=120,"Clip timing");
            for(int n=0;n<joints;n++) values[i*joints+n]=Local.Read(input);
        }
    }
    public void Sample(float seconds, Local[] result)
    {
        Bank.Check(seconds>=0 && seconds<=Seconds && result.Length==count,"Outside take");
        int f=Array.BinarySearch(Keys,seconds);
        if(f>=0)
        {
            Array.Copy(values,f*count,result,0,count);
            return;
        }
        int b=~f,a=b-1;
        float amount=(seconds-Keys[a])/(Keys[b]-Keys[a]);
        for(int n=0;n<count;n++) result[n]=Local.Blend(values[a*count+n],values[b*count+n],amount);
    }
}

internal sealed class Bank
{
    internal const uint Marker=0x31414941; // AIA1
    internal readonly int[] Parent;
    internal readonly string[] Names;
    internal readonly Dictionary<string,Take> Clips=new(StringComparer.Ordinal);
    internal static void Check(bool ok,string detail)
    {
        if(!ok) throw new InvalidDataException(detail);
    }
    internal static Vector3 Vec(BinaryReader input)
    {
        var v=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
        Check(float.IsFinite(v.LengthSquared()),"Bad vector");
        return v;
    }
    internal Bank(byte[] data)
    {
        Check(data.Length<=32*1024*1024,"Pose bank length");
        using var r=new BinaryReader(new MemoryStream(data,false));
        Check(r.ReadUInt32()==Marker,"Pose bank format");
        int joints=r.ReadInt32();
        Check(joints>0 && joints<=512,"Bone count");
        Parent=new int[joints];
        Names=new string[joints];
        for(int i=0;i<joints;i++)
        {
            Parent[i]=r.ReadInt32();
            Check(i==0 ? Parent[i]==-1 : Parent[i]>=0 && Parent[i]<i,"Topology");
            Names[i]=r.ReadString();
            Check(Names[i].Length is >0 and <=256,"Empty bone");
        }
        int clips=r.ReadInt32();
        Check(clips is >0 and <=128,"Take count");
        for(int i=0;i<clips;i++)
        {
            string name=r.ReadString();
            Check(name.Length is >0 and <=80 && !Clips.ContainsKey(name),"Duplicate take");
            Clips.Add(name,new Take(r,joints));
        }
        Check(r.BaseStream.Position==data.Length,"Unexpected pose payload");
        Check(Clips.ContainsKey("Idle0") && Clips.ContainsKey("Move"),"Missing core motion");
    }
}
