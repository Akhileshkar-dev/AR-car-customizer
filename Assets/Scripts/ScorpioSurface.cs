using UnityEngine;
using Finish = HondaExterior.Finish;

[DisallowMultipleComponent]
public sealed class ScorpioSurface : MonoBehaviour
{
    [System.Serializable]
    public struct Slot
    {
        public Renderer renderer;
        public int index;
    }

    [SerializeField] Slot[] targets;
    [SerializeField] Material factory;
    public System.Collections.Generic.IReadOnlyList<Slot> Targets => targets;
    public Material Factory => factory;
    public Shader projection;
    public Texture2D carbon, weave, titanium, forged, chips, brushed, grain;
    public Finish Current {get; private set;}
    public Color? Selected {get; private set;}
    Material lit, mapped;
    Matrix4x4 last;
    public void SetColour(Color colour) { Selected=colour; Refresh(); }
    public bool Apply(Finish finish)
    {
        if (finish==Finish.Original) { RestoreFactory(); return true; }
        if (finish != Finish.MatteBlack && (!projection || !projection.isSupported))
        {
            Debug.LogError("Scorpio finish shader unavailable.", this);
            return false;
        }
        Current=finish;
        Refresh();
        return true;
    }
    void LateUpdate()
    {
        if(mapped && last!=transform.worldToLocalMatrix)
            mapped.SetMatrix("_WorldToCar",last=transform.worldToLocalMatrix);
    }
    void Refresh()
    {
        Color tint=Selected ?? factory.GetColor("_BaseColor");
        if(Current==Finish.Original || Current==Finish.MatteBlack)
        {
            if(!lit) lit=new Material(factory){hideFlags=HideFlags.HideAndDontSave};
            lit.CopyPropertiesFromMaterial(factory);
            if(Current==Finish.MatteBlack)
            {
                tint=new Color(.018f,.019f,.022f);
                lit.SetFloat("_Metallic",.02f);
                lit.SetFloat("_Smoothness",.23f);
            }
            lit.SetColor("_BaseColor",tint);
            Bind(lit);
            return;
        }
        void Project(Texture2D map,Texture2D normal,float repeats,float relief,float metal,float smooth,float contrast,float brightness)
        {
            if(!projection || !projection.isSupported || !map || (relief>0 && !normal))
                throw new System.InvalidOperationException("Missing Scorpio finish resource for "+Current);
            if(!mapped) mapped=new Material(projection){hideFlags=HideFlags.HideAndDontSave};
            Color c = Current == Finish.ForgedCarbon ? new Color(.42f,.43f,.44f) : tint * brightness;
            c.a = tint.a;
            mapped.SetMatrix("_WorldToCar",last=transform.worldToLocalMatrix);
            mapped.SetColor("_BaseColor",c);
            mapped.SetTexture("_BaseMap",map);
            mapped.SetTexture("_BumpMap",normal);
            mapped.SetFloat("_Repeat",repeats);
            mapped.SetFloat("_BumpScale",relief);
            mapped.SetFloat("_Metallic",metal);
            mapped.SetFloat("_Smoothness",smooth);
            mapped.SetFloat("_Contrast",contrast);
            Bind(mapped);
        }
        switch(Current)
        {
            case Finish.Carbon: Project(carbon,weave,2.8f,.075f,.38f,.58f,1.08f,.47f); break;
            case Finish.Titanium: Project(titanium,null,.64f,0,.74f,.64f,.66f,.8f); break;
            case Finish.ForgedCarbon: Project(forged,chips,.95f,0f,.24f,.54f,1.45f,1f); break;
            case Finish.BrushedAluminium: Project(brushed,grain,.75f,.1f,.7f,.48f,.93f,.78f); break;
            default: throw new System.ArgumentOutOfRangeException();
        }
    }
    void Bind(Material next)
    {
        foreach(var t in targets)
        {
            if(!t.renderer || !t.renderer.transform.IsChildOf(transform)) throw new System.InvalidOperationException("Invalid panel");
            var slots=t.renderer.sharedMaterials;
            var old=slots[t.index];
            if(old==next) continue;
            if(!old || (old!=factory && old!=lit && old!=mapped)) throw new System.InvalidOperationException(t.renderer.name);
            slots[t.index]=next;
            t.renderer.sharedMaterials=slots;
        }
    }
    public void RestoreFactory()
    {
        Bind(factory);
        Current=Finish.Original;
        Selected=null;
    }
    void OnDisable()
    {
        if(!lit && !mapped) return;
        foreach(var t in targets)
        {
            if(!t.renderer) continue;
            var a=t.renderer.sharedMaterials;
            if(t.index>=a.Length || !a[t.index] || (a[t.index]!=lit && a[t.index]!=mapped)) continue;
            a[t.index]=factory;
            t.renderer.sharedMaterials=a;
        }
        foreach(var m in new[]{lit,mapped}) if(m){ if(Application.isPlaying) Destroy(m); else DestroyImmediate(m); }
        lit=mapped=null;
        Selected=null;
        Current=Finish.Original;
    }
}
