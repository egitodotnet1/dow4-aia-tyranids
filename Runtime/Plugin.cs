// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
// Presentation only. No simulation patches. Attach to approved local infantry leases.
using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using Obj=UnityEngine.Object;
using Demeisen.Council.Playback;

namespace Demeisen.Council.Runtime;

[BepInPlugin(Id,"AI Apocalypse · Council capacity","0.1.6")]
[BepInDependency("dow4.modkit",BepInDependency.DependencyFlags.HardDependency)]
public sealed class Plugin:BasePlugin
{
    public const string Id="demeisen.aia.council.infantry";
    internal static ManualLogSource Sink;
    static readonly HashSet<string> seen=new(StringComparer.Ordinal);
    internal static void Failure(string where,Exception e)
    {
        if(seen.Add(where)) Sink.LogWarning("Council / "+where+" / "+e.GetBaseException().Message);
    }
    public override void Load()
    {
        Sink=Log;
        try
        {
            var kit=Path.Combine(Paths.PluginPath,"DoW4.ModKit","DoW4.ModKit.dll");
            Bank.Check(Item.Digest(File.ReadAllBytes(kit))==Catalog.ModKit,"Inspect this ModKit version");
            var allowed=new Dictionary<string,Item>(StringComparer.Ordinal);
            foreach(var item in Catalog.All())
            {
                try {item.Verify(Paths.PluginPath);allowed.Add(item.Unit,item);}
                catch(Exception ex){Failure(item.Unit,ex);}
            }
            if(allowed.Count==0){Log.LogWarning("Council / no matching model files");return;}
            ClassInjector.RegisterTypeInIl2Cpp<CouncilView>();
            var runner=new GameObject("Demeisen Council infantry");
            Obj.DontDestroyOnLoad(runner);
            runner.hideFlags=HideFlags.HideAndDontSave;
            runner.AddComponent<CouncilView>();
            LeaseBridge.Attach(allowed);
            Log.LogInfo("Council / private model records accepted "+allowed.Count);
        }
        catch(Exception ex) {Failure("infantry companion disabled",ex);}
    }
}

public sealed class CouncilView:MonoBehaviour
{
    public CouncilView(IntPtr p):base(p){}
    void LateUpdate()
    {
        try {LeaseBridge.Draw(Time.deltaTime);}
        catch(Exception ex){Plugin.Failure("presentation step",ex);}
    }
    void OnDestroy()=>LeaseBridge.Close();
}

internal static class LeaseBridge
{
    static readonly Dictionary<object,Body> current=new(ReferenceEqualityComparer.Instance);
    static readonly Dictionary<string,Avatar> meshes=new(StringComparer.Ordinal);
    static readonly HashSet<string> unavailable=new(StringComparer.Ordinal);
    static readonly List<object> dead=new();
    static Dictionary<string,Item> allowed;
    static FieldInfo rule,unit,owner,renderer,animator,names;
    static MethodInfo populate;
    static ConstructorInfo create;
    static int serial;
    static bool ready;
    static FieldInfo Field(Type type,string field)=>AccessTools.Field(type,field)
        ??throw new MissingFieldException(type.FullName,field);
    static MethodInfo Method(Type type,string method)=>AccessTools.Method(type,method)
        ??throw new MissingMethodException(type.FullName,method);
    internal static void Attach(Dictionary<string,Item> entries)
    {
        var lease=AccessTools.TypeByName("DoW4.ModKit.Visuals.InfantrySkinLease")
            ??throw new TypeLoadException("Missing infantry interface");
        var file=AccessTools.TypeByName("DoW4.ModKit.Visuals.SkinFile")
            ??throw new TypeLoadException("Missing skin reader");
        rule=Field(lease,"Rule");unit=Field(rule.FieldType,"Unit");
        owner=Field(lease,"Owner");renderer=Field(lease,"explicitSkin");animator=Field(lease,"animator");
        names=Field(file,"Names");
        create=AccessTools.Constructor(file,new[]{typeof(string)})??throw new MissingMethodException("SkinFile");
        populate=Method(file,"Populate");
        var add=Method(lease,"RouteB");var remove=Method(lease,"Restore");
        var patches=new Harmony(Plugin.Id);
        patches.Patch(remove,prefix:new HarmonyMethod(typeof(LeaseBridge),nameof(BeforeRestore)));
        patches.Patch(add,postfix:new HarmonyMethod(typeof(LeaseBridge),nameof(AfterAccept)));
        allowed=entries;ready=true;
    }
    internal static void Populate(string path,Mesh mesh,int boneCount)
    {
        object source=create.Invoke(new object[]{path});
        var joints=(string[])names.GetValue(source);
        Bank.Check(joints.Length==boneCount,"Palette count");
        for(int i=0;i<joints.Length;i++)Bank.Check(joints[i]=="AIA_"+i,"Palette order");
        populate.Invoke(source,new object[]{mesh});
    }
    static void AfterAccept(object __instance)
    {
        if(!ready || current.ContainsKey(__instance))return;
        Body request=null;
        string id="lease";
        try
        {
            id=unit.GetValue(rule.GetValue(__instance)) as string;
            if(id==null || !allowed.TryGetValue(id,out Item item) || unavailable.Contains(id))return;
            var skin=renderer.GetValue(__instance) as SkinnedMeshRenderer;
            if(!skin || !skin.sharedMesh || skin.sharedMesh.subMeshCount!=1 || skin.sharedMaterials.Length!=1)return;
            var source=animator.GetValue(__instance) as Animator;
            if(!source)return;
            if(!meshes.TryGetValue(id,out Avatar model) || !model.Mesh)
            {
                try {meshes[id]=model=new Avatar(item);}
                catch {unavailable.Add(id);throw;}
            }
            int uid=(int)owner.GetValue(__instance);
            request=new Body(model,skin,uid,++serial);
            request.Install(source);
            current.Add(__instance,request);
        }
        catch(Exception e)
        {
            request?.Release();
            Plugin.Failure("could not present "+id,e);
        }
    }
    static void BeforeRestore(object __instance)
    {
        if(current.Remove(__instance,out Body body))body.Release();
    }
    internal static void Draw(float dt)
    {
        if(!ready || dt<=0 || current.Count==0)return;
        dead.Clear();
        foreach(var kv in current)
        {
            try {if(kv.Value.Draw(dt)) continue;}
            catch(Exception e){Plugin.Failure("actor step",e);}
            dead.Add(kv.Key);
        }
        foreach(var key in dead)BeforeRestore(key);
    }
    internal static void Close()
    {
        ready=false;
        foreach(var body in current.Values)body.Release();
        current.Clear();
        foreach(var model in meshes.Values)model.ReleaseSurfaces();
        meshes.Clear();
    }
}
