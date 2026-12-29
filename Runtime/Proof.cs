// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace Demeisen.Council.Playback;

// Entries and paths are generated at build time from files in the private staging directory.
internal sealed record Item(string Unit,string Key,string Prefix,float Stride,float[] Low,float[] High,
    string Manifest, Dictionary<string,string> Digests)
{
    string PathFor(string plugins,string relative)
    {
        string root=Path.GetFullPath(plugins).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
        string full=Path.GetFullPath(Path.Combine(root,relative.Replace('/',Path.DirectorySeparatorChar)));
        Bank.Check(full.StartsWith(root,StringComparison.OrdinalIgnoreCase),"Asset outside plugin folder");
        return full;
    }
    public string PathOf(string plugins,string leaf)=>PathFor(plugins,Prefix+"/"+leaf);
    public static string Digest(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    public void Verify(string plugins)
    {
        Bank.Check(Digests.ContainsKey(Manifest) && Digests.ContainsKey(Prefix+"/Rig.mkskin")
            && Digests.ContainsKey(Prefix+"/Clips.pose"),"Incomplete rig record");
        foreach(var kv in Digests)
        {
            string file=PathFor(plugins,kv.Key);
            Bank.Check(new FileInfo(file).Length is >0 and <=64*1024*1024,"Asset length");
            Bank.Check(Digest(File.ReadAllBytes(file))==kv.Value,"Changed input "+kv.Key);
        }
    }
    public Bank BankFor(string plugins)
    {
        var data=File.ReadAllBytes(PathOf(plugins,"Clips.pose"));
        Bank.Check(Digest(data)==Digests[Prefix+"/Clips.pose"],"Changed poses");
        return new Bank(data);
    }
}
