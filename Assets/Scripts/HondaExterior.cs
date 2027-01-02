using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(CarColorChanger))]
public sealed class HondaExterior : MonoBehaviour
{
    public enum Finish { Original, Carbon, Titanium, ForgedCarbon, MatteBlack, BrushedAluminium }

    [SerializeField] private Material factory;
    [SerializeField] private Shader projection;
    [SerializeField] private Texture2D carbon, carbonNormal, titanium, forged, forgedNormal, brushed, brushedNormal;

    private readonly List<Material> materials = new(5);
    private readonly List<(Renderer renderer, int index)> slots = new(4);
    private Material paint;
    private Finish finish;
    private Color tint;

    private bool Bind()
    {
        if (paint) return true;
        var parts = GetComponent<CarColorChanger>().bodyParts;
        slots.Clear();
        if (factory && projection && parts != null && parts.Length == 4)
        {
            foreach (var part in parts)
            {
                if (!part || !part.transform.IsChildOf(transform)) break;
                part.GetSharedMaterials(materials);
                int index = materials.IndexOf(factory);
                if (index < 0 || materials.LastIndexOf(factory) != index) break;
                if (slots.Exists(slot => slot.renderer == part)) break;
                slots.Add((part, index));
            }
        }
        if (slots.Count != 4)
        {
            Debug.LogError("Honda exterior requires four distinct local factory paint slots.", this);
            slots.Clear();
            return false;
        }
        tint = factory.color;
        paint = new Material(factory);
        return true;
    }

    private bool Assign(Material replacement)
    {
        // Validate every binding before touching any renderer.
        foreach (var slot in slots)
        {
            slot.renderer.GetSharedMaterials(materials);
            if (slot.index >= materials.Count ||
                (materials[slot.index] != factory && materials[slot.index] != paint))
            {
                Debug.LogError("Honda paint assignment changed unexpectedly.", slot.renderer);
                return false;
            }
        }
        foreach (var slot in slots)
        {
            slot.renderer.GetSharedMaterials(materials);
            if (materials[slot.index] == replacement) continue;
            materials[slot.index] = replacement;
            slot.renderer.SetSharedMaterials(materials);
        }
        return true;
    }

    public void SetColour(Color colour)
    {
        if (!Bind()) return;
        tint = colour;
        if (finish == Finish.Original)
        {
            BasePaint(tint);
            Assign(paint);
        }
        else Apply(finish);
    }

    public bool Apply(Finish next)
    {
        if (next == Finish.Original) return Restore();
        if (!Bind()) return false;
        if (!projection.isSupported && next != Finish.MatteBlack)
        {
            Debug.LogError("Honda finish shader is unsupported on this device.", this);
            return false;
        }

        switch (next)
        {
            case Finish.MatteBlack:
                BasePaint(new Color(.018f, .019f, .022f));
                paint.SetFloat("_Metallic", .02f);
                paint.SetFloat("_Smoothness", .23f);
                break;
            case Finish.Carbon:
                if (!Profile(carbon, carbonNormal, .42f, .58f, 2.2f, .06f, 1.1f, 1f)) return false;
                break;
            case Finish.Titanium:
                if (!Profile(titanium, null, .77f, .65f, .72f, 0, .65f, .92f)) return false;
                break;
            case Finish.ForgedCarbon:
                if (!Profile(forged, forgedNormal, .24f, .54f, .95f, 0f, 1.45f, 1f)) return false;
                break;
            case Finish.BrushedAluminium:
                if (!Profile(brushed, brushedNormal, .72f, .51f, .85f, .11f, .8f, 1f)) return false;
                break;
            default: return false;
        }
        if (!Assign(paint)) return false;
        finish = next;
        return true;
    }

    private void BasePaint(Color colour)
    {
        paint.shader = factory.shader;
        paint.CopyPropertiesFromMaterial(factory);
        paint.color = colour;
    }

    private bool Profile(Texture2D map, Texture2D normal, float metal, float smooth,
        float repeat, float relief, float contrast, float brightness)
    {
        if (!map || (relief > 0 && !normal))
        {
            Debug.LogError("Missing Honda finish texture.", this);
            return false;
        }
        paint.shader = projection;
        paint.shaderKeywords = System.Array.Empty<string>();
        paint.renderQueue = -1;
        Color colour = map == carbon ? new Color(.22f, .23f, .24f) :
            map == forged ? new Color(.42f, .43f, .44f) : tint * brightness;
        colour.a = 1;
        paint.SetColor("_BaseColor", colour);
        paint.SetFloat("_Metallic", metal);
        paint.SetFloat("_Smoothness", smooth);
        paint.SetFloat("_Contrast", contrast);
        paint.SetFloat("_BumpScale", relief);
        paint.SetFloat("_Repeat", repeat * slots[0].renderer.transform.lossyScale.x / transform.lossyScale.x);
        paint.SetTexture("_BaseMap", map);
        paint.SetTexture("_BumpMap", normal);
        return true;
    }

    public bool Restore()
    {
        if (!paint) return true;
        if (!Assign(factory)) return false;
        finish = Finish.Original;
        tint = factory.color;
        return true;
    }

    private void OnDestroy()
    {
        if (paint) Destroy(paint);
    }
}
