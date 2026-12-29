using System.Collections.Generic;
using UnityEngine;

// One place for "did this effect's card actually get its texture". Every effect driver reports
// through here instead of carrying its own LogBind, because three builds in a row died on an
// inner class calling an unqualified method of its outer class (CS0103), and the fix is to have
// no owner to qualify: TexLog is its own top-level class, so a call from anywhere is a plain
// static call (Kesho, 2026-12-29).
public static class TexLog
{
    static readonly HashSet<string> seen=new HashSet<string>();
    static readonly Dictionary<string,int> missing=new Dictionary<string,int>();

    public static void Reset(string tag)
    {
        missing[tag]=0;
        var drop=new List<string>();
        foreach(var k in seen) if(k.StartsWith(tag+"|")) drop.Add(k);
        foreach(var k in drop) seen.Remove(k);
    }

    public static int MissingFor(string tag)
    {
        int v; return missing.TryGetValue(tag,out v)?v:0;
    }

    // countsAsMissing=false for parts that are meant to carry no texture (stone shards, the
    // opaque ground of the cannon): those must not inflate the number.
    public static void Bind(string tag,string matName,Texture2D tex,Material m,bool countsAsMissing)
    {
        if(countsAsMissing&&tex==null){
            int v; missing.TryGetValue(tag,out v);
            missing[tag]=v+1;
        }
        string key=tag+"|"+matName;
        if(!seen.Add(key)) return;
        Debug.Log("[TKTEX] "+tag+": "+matName+" -> "+(tex!=null?tex.name:"NONE")+
                  " shader="+(m!=null?m.shader.name:"none")+
                  " queue="+(m!=null?m.renderQueue:-1)+
                  " alphaBlend="+(m!=null&&(m.shader.name.IndexOf("Sprites")>=0||m.renderQueue>=3000)));
    }
}
