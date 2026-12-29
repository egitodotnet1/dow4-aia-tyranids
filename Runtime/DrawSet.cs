// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
using System;
using System.IO;
using BepInEx;
using UnityEngine;
using Obj=UnityEngine.Object;
using Demeisen.Council.Playback;

namespace Demeisen.Council.Runtime;

internal sealed partial class Avatar
{
    internal Mesh Blade {get;private set;}

    void LoadSecond()
    {
        if(Item.Key!="DireAvenger")return;
        string path=Item.PathOf(Paths.PluginPath,"Blade.mkskin");
        Playback.Bank.Check(Playback.Item.Digest(File.ReadAllBytes(path))==Item.Digests[Item.Prefix+"/Blade.mkskin"],
            "Weapon shape changed");
        var variant=new Mesh();
        try
        {
            LeaseBridge.Populate(path,variant,Bank.Parent.Length);
            Playback.Bank.Check(variant.subMeshCount==1 && variant.vertexCount==Mesh.vertexCount,
                "Melee shape has a different palette or material count");
            variant.name=Mesh.name+" / blade";
            variant.bounds=Bounds;
            variant.hideFlags=HideFlags.HideAndDontSave;
            Blade=variant;
        }
        catch {Obj.Destroy(variant);throw;}
    }
    internal void ReleaseSurfaces()
    {
        if(Blade)Obj.Destroy(Blade);
        if(Mesh)Obj.Destroy(Mesh);
    }
}

internal sealed partial class Body
{
    Mesh displayed,requested;
    bool OwnsMesh()
    {
        if(!renderer||!anchor||renderer.rootBone!=anchor)return false;
        var current=renderer.sharedMesh;
        return current && ((displayed && current==displayed)||(requested && current==requested));
    }
    void MatchSurface()
    {
        if(model.Item.Key!="DireAvenger")return;
        Mesh target=Armament.Alternate(model.Item,clock.Current)?model.Blade:model.Mesh;
        if(!target)throw new InvalidDataException("Missing action surface");
        if(target==displayed)return;
        if(!OwnsMesh())throw new InvalidOperationException("Renderer changed");
        // Track the pending surface before calling a setter which may throw after assignment.
        requested=target;
        renderer.sharedMesh=target;
        if(renderer.sharedMesh!=target||renderer.rootBone!=anchor||renderer.bones.Length!=bones.Length)
            throw new InvalidDataException("Mesh change did not preserve attachment");
        displayed=target;
        requested=null;
    }
}
