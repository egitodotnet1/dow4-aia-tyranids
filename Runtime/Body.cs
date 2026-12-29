// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
using System;
using System.IO;
using BepInEx;
using UnityEngine;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Obj=UnityEngine.Object;
using Battle=KingArt.BattleLib.Battle;
using State=KingArt.BattleLib.Entities.Control.UnitStateType;
using Order=KingArt.BattleLib.Entities.Control.UnitOrderType;
using Demeisen.Council.Playback;

namespace Demeisen.Council.Runtime;

internal sealed partial class Avatar
{
    internal readonly Bank Bank;
    internal readonly Item Item;
    internal readonly Mesh Mesh;
    internal readonly Bounds Bounds;
    internal Avatar(Item item)
    {
        Item=item;
        Bank=item.BankFor(Paths.PluginPath);
        string source=item.PathOf(Paths.PluginPath,"Rig.mkskin");
        Playback.Bank.Check(Playback.Item.Digest(File.ReadAllBytes(source))==item.Digests[item.Prefix+"/Rig.mkskin"],
            "Changed body geometry");
        Vector3 V(float[] p)=>new(p[0],p[1],p[2]);
        Vector3 lo=V(item.Low),hi=V(item.High);
        Bounds=new Bounds((lo+hi)*.5f,(hi-lo)*1.15f+Vector3.one*.35f);
        Mesh=new Mesh();
        try
        {
            LeaseBridge.Populate(source,Mesh,Bank.Parent.Length);
            Playback.Bank.Check(Mesh.subMeshCount==1 && Mesh.vertexCount>0,"Unexpected drawing surface");
            Mesh.name="AIA Council "+item.Key;Mesh.bounds=Bounds;
            Mesh.hideFlags=HideFlags.HideAndDontSave;
            LoadSecond();
        }
        catch {Obj.Destroy(Mesh);throw;}
    }
}

internal sealed partial class Body
{
    readonly Avatar model;
    readonly int uid;
    readonly Controller clock;
    readonly SkinnedMeshRenderer renderer;
    readonly Transform[] bones;
    readonly Mesh original;
    readonly Transform root;
    readonly Il2CppReferenceArray<Transform> saved;
    readonly Bounds bounds;
    readonly Local[] sent;
    Transform anchor;
    float pending,elapsed,speed;
    Vector3 previous;
    Intent intent;
    bool installing,owns,posed,closed;
    internal Body(Avatar avatar,SkinnedMeshRenderer renderer,int owner,int serial)
    {
        this.renderer=renderer;
        model=avatar;uid=owner;
        original=renderer.sharedMesh;
        root=renderer.rootBone;saved=renderer.bones;bounds=renderer.localBounds;
        clock=new Controller(avatar.Bank,avatar.Item.Stride,unchecked(101*serial+owner),March.CanUse(avatar.Item,avatar.Bank));
        sent=new Local[avatar.Bank.Parent.Length];
        bones=new Transform[sent.Length];
    }
    internal void Install(Animator stock)
    {
        var frame=stock.transform;
        for(int i=0;i<4 && frame.parent && frame.up.y<.55f;i++) frame=frame.parent;
        if(frame.up.y<.55f)throw new InvalidDataException("No upright model root");
        anchor=new GameObject("AIA_"+model.Item.Key).transform;
        anchor.SetParent(frame,false);
        previous=anchor.position;
        for(int i=0;i<bones.Length;i++)
        {
            int p=model.Bank.Parent[i];
            var node=new GameObject("AC_"+i).transform;
            node.SetParent(p<0?anchor:bones[p],false);
            bones[i]=node;
        }
        Apply();
        var palette=new Il2CppReferenceArray<Transform>(bones);
        installing=true;
        renderer.bones=palette;
        renderer.rootBone=anchor;
        renderer.sharedMesh=model.Mesh;
        renderer.localBounds=model.Bounds;
        if(renderer.sharedMesh!=model.Mesh || renderer.rootBone!=anchor || renderer.bones.Length!=bones.Length)
            throw new InvalidDataException("Renderer did not retain the requested rig");
        displayed=model.Mesh;owns=true;installing=false;
    }
    void Apply()
    {
        for(int i=0;i<bones.Length;i++)
        {
            var next=clock.Result[i];
            var old=sent[i];
            if(!posed || next.T!=old.T || next.R!=old.R)
                bones[i].SetLocalPositionAndRotation(new Vector3(next.T.X,next.T.Y,next.T.Z),
                    new Quaternion(next.R.X,next.R.Y,next.R.Z,next.R.W));
            if(!posed || next.S!=old.S)bones[i].localScale=new Vector3(next.S.X,next.S.Y,next.S.Z);
            sent[i]=next;
        }
        posed=true;
    }
    Intent ReadIntent()
    {
        try
        {
            var service=Battle.BehaviourSystem;
            if(uid<0 || service==null)return Intent.None;
            if(service.TryGetCurrentCombatState(uid,out State state))
            {
                if(state==State.MoveAndMelee || state==State.CombatMelee)return Intent.Melee;
                if(state==State.MoveAndRanged || state==State.CombatRanged)return Intent.Fire;
                if(state==State.Disabled || state==State.Moving)return Intent.None;
            }
            if(model.Bank.Clips.ContainsKey("Build") && service.TryGetActiveOrder(uid,out Order order)
                && order==Order.Construct)return Intent.Build;
        }
        catch(Exception ex){Plugin.Failure("combat state",ex);}
        return Intent.None;
    }
    internal bool Draw(float dt)
    {
        if(closed || !renderer || !anchor || !model.Mesh || !OwnsMesh())return false;
        pending+=dt;
        if(pending<(renderer.isVisible?1f/60f-.0005f:.24f))return true;
        var position=anchor.position;
        var shift=position-previous;
        var scale=anchor.lossyScale;
        float meters=MathF.Sqrt(shift.x*shift.x+shift.z*shift.z);
        float velocity=meters/pending;
        velocity=velocity>68 ? 0 : velocity/Math.Max(.01f,(Math.Abs(scale.x)+Math.Abs(scale.z))*.5f);
        speed+=(velocity-speed)*Math.Min(1,pending*9);
        elapsed-=pending;
        if(elapsed<=0) {intent=ReadIntent();elapsed=.10f;}
        clock.Tick(pending,speed,intent);
        previous=position;pending=0;
        MatchSurface();
        Apply();
        return true;
    }
    internal void Release()
    {
        if(closed)return;
        closed=true;
        try
        {
            if(renderer && original && (installing || (owns && OwnsMesh())))
            {
                renderer.sharedMesh=original;
                renderer.bones=saved;
                renderer.rootBone=root;
                renderer.localBounds=bounds;
            }
        }
        catch(Exception ex){Plugin.Failure("restore renderer",ex);}
        if(!anchor)return;
        // Destroy runs later in the frame. Keep the extra hierarchy out of the stock
        // Animator's immediate restore and OptimizeTransformHierarchy call.
        try
        {
            anchor.gameObject.SetActive(false);
            anchor.SetParent(null,false);
        }
        catch(Exception ex){Plugin.Failure("detach display skeleton",ex);}
        try {if(anchor)Obj.Destroy(anchor.gameObject);}
        catch(Exception ex){Plugin.Failure("remove display skeleton",ex);}
    }
}
