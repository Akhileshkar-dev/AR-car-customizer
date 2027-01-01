using UnityEngine;
using Finish = HondaExterior.Finish;

[DisallowMultipleComponent, RequireComponent(typeof(CarColorChanger))]
public sealed class CretaExterior : MonoBehaviour
{
    Renderer[] panels;
    [SerializeField] Material factory;
    [SerializeField] Shader projection;
    [SerializeField] Texture2D carbon, carbonNormal, titanium, forged, forgedNormal, brushed, brushedNormal;
    Material lit, mapped;
    Color tint;
    float units;
    public Finish Current { get; private set; }
    public Color Tint => tint;

    bool Bind()
    {
        if (lit) return true;
        panels = GetComponent<CarColorChanger>().bodyParts;
        if (!factory || !factory.HasProperty("_BaseColor") || panels == null || panels.Length != 9)
        {
            Debug.LogError("Creta requires a factory paint material and nine paint renderers.", this);
            return false;
        }
        var unique = new System.Collections.Generic.HashSet<Renderer>();
        foreach (var r in panels)
            if (!r || !unique.Add(r) || !r.transform.IsChildOf(transform) || r.sharedMaterials.Length != 1 ||
                r.sharedMaterial != factory || r.localToWorldMatrix != panels[0].localToWorldMatrix)
            {
                Debug.LogError("Check Creta paint assignment or projection alignment.", this);
                return false;
            }
        // Project from each panel's identical model space, independent of placement scale.
        units = panels[0].transform.lossyScale.x / transform.lossyScale.x;
        tint = factory.color;
        lit = new Material(factory) { name="Creta paint (instance)" };
        return true;
    }

    // A missing texture must never disable paint or a different finish.
    bool PrepareFinish(Finish next)
    {
        if (next == Finish.MatteBlack) return true;
        if (!projection || !projection.isSupported)
        {
            Debug.LogError($"Creta {next}: projection shader missing or unsupported.", this);
            return false;
        }

        if (next == Finish.ForgedCarbon && !forged)
            forged = Resources.Load<Texture2D>("CarTextures/forged_carbon_2k_color");

        bool ready = next switch
        {
            Finish.Carbon => carbon && carbonNormal,
            Finish.Titanium => titanium != null,
            Finish.ForgedCarbon => forged && forgedNormal,
            Finish.BrushedAluminium => brushed && brushedNormal,
            _ => false
        };
        if (!ready)
        {
            Debug.LogError($"Creta {next}: missing finish texture or normal map.", this);
            return false;
        }
        if (!mapped) mapped = new Material(projection) { name="Creta finish (instance)" };
        return true;
    }

    bool ValidSlots()
    {
        foreach (var panel in panels)
        {
            if (panel && (panel.sharedMaterial == factory || panel.sharedMaterial == lit ||
                (mapped && panel.sharedMaterial == mapped))) continue;
            Debug.LogError("Creta exterior paint binding changed.", this);
            return false;
        }
        return true;
    }

    void Assign(Material next)
    {
        foreach (var panel in panels)
            if (panel.sharedMaterial != next) panel.sharedMaterial = next;
    }

    public bool RestoreFactory()
    {
        if (!lit) return true;
        if (!ValidSlots()) return false;
        Current = Finish.Original;
        tint = factory.color;
        Assign(factory);
        return true;
    }

    public void SetColour(Color colour)
    {
        if (!Bind() || !ValidSlots()) return;
        colour.a = factory.color.a;
        tint = colour;
        Refresh();
    }

    public bool Apply(Finish next)
    {
        if (next == Finish.Original) return RestoreFactory();
        if (!Bind() || !ValidSlots() || !PrepareFinish(next)) return false;
        Current = next;
        Refresh();
        return true;
    }

    void Refresh()
    {
        switch (Current)
        {
            case Finish.Original:
                lit.CopyPropertiesFromMaterial(factory);
                lit.color = tint;
                Assign(lit);
                break;
            case Finish.MatteBlack:
                lit.CopyPropertiesFromMaterial(factory);
                lit.color = new Color(.018f,.019f,.022f);
                lit.SetFloat("_Metallic",.02f);
                lit.SetFloat("_Smoothness",.23f);
                Assign(lit);
                break;
            // Map, normal, metallic, smoothness, repeats per metre, relief, contrast, brightness.
            case Finish.Carbon: Project(carbon,carbonNormal,.39f,.59f,3.6f,.07f,1.05f,.43f); break;
            case Finish.Titanium: Project(titanium,null,.74f,.64f,.68f,0,.67f,.78f); break;
            case Finish.ForgedCarbon: Project(forged,forgedNormal,.28f,.57f,5.7f,.06f,.76f,.37f); break;
            case Finish.BrushedAluminium: Project(brushed,brushedNormal,.69f,.49f,.8f,.1f,.92f,.76f); break;
            default: throw new System.ArgumentOutOfRangeException();
        }
    }

    void Project(Texture2D grain, Texture2D normal, float metal, float smooth, float density,
                 float relief, float contrast, float brightness)
    {
        Color c = tint * brightness;
        c.a = tint.a;
        mapped.SetColor("_BaseColor",c);
        mapped.SetTexture("_BaseMap",grain);
        mapped.SetTexture("_BumpMap",normal);
        mapped.SetFloat("_Metallic",metal);
        mapped.SetFloat("_Smoothness",smooth);
        mapped.SetFloat("_Repeat",density*units);
        mapped.SetFloat("_BumpScale",relief);
        mapped.SetFloat("_Contrast",contrast);
        Assign(mapped);
    }

    void OnDestroy()
    {
        if (lit && panels != null)
            foreach (var p in panels)
                if (p && (p.sharedMaterial == lit || (mapped && p.sharedMaterial == mapped))) p.sharedMaterial = factory;
        if (lit) Destroy(lit);
        if (mapped) Destroy(mapped);
    }
}


