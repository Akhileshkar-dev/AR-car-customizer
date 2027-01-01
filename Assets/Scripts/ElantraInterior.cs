using System.Collections.Generic;
using UnityEngine;

// All mutable state belongs to this placed instance. The original materials
// remain untouched, including the two different materials on the steering rim.
public sealed class ElantraInterior : MonoBehaviour
{
    public Transform driverEyePoint, dashboardLookTarget;
    public Shader finishShader;
    public MeshRenderer seats, dashboard, doors, grip, gripMain, accents;
    // Multi-mesh interiors can supply a complete group instead of the single renderer.
    [SerializeField] private MeshRenderer[] seatRenderers, doorRenderers, accentRenderers;
    public Texture2D leatherNormal, suede, suedeNormal, carbon, carbonNormal, metal, metalNormal;

    // Optional per-prefab settings. Existing Elantra bindings use two grips,
    // native shader units and the camera controller's standard clip distance.
    [SerializeField] private bool singleSteeringRenderer;
    [SerializeField, Min(0)] private float projectionScale = 1f;
    [SerializeField, Min(0)] private float localNearClip;

    public float CameraNearClip(float fallback) => localNearClip > 0f
        ? Mathf.Min(fallback, Mathf.Max(.0001f, localNearClip * Mathf.Abs(transform.lossyScale.z)))
        : fallback;

    [System.Serializable]
    struct CabinSlot
    {
        public InteriorMaterialCategory category;
        public MeshRenderer panel;
        public int slot;
        public Material factory;
    }

    [SerializeField] CabinSlot[] cabinSlots;

    // A panel can contain protected materials or multiple independently bound slots.
    void BindSlots()
    {
        var seen = new HashSet<(MeshRenderer, int)>();
        var panels = new Dictionary<InteriorMaterialCategory, List<MeshRenderer>>();
        foreach (var entry in cabinSlots)
        {
            var panel = entry.panel;
            if (!panel || !panel.transform.IsChildOf(transform) || !entry.factory ||
                entry.category < InteriorMaterialCategory.Seats || entry.category > InteriorMaterialCategory.Accents ||
                entry.slot < 0 || entry.slot >= panel.sharedMaterials.Length ||
                panel.sharedMaterials[entry.slot] != entry.factory || !seen.Add((panel, entry.slot)))
            {
                Debug.LogError($"Invalid cabin slot for {entry.category} on {panel} at {entry.slot}", this);
                return;
            }

            if (!panels.TryGetValue(entry.category, out var list))
                panels.Add(entry.category, list = new List<MeshRenderer>());
            if (!list.Contains(panel)) list.Add(panel);
        }
        foreach (var pair in panels)
            groups.Add(pair.Key, new Group { targets = pair.Value.ToArray(), indexed = true });
    }

    void SetSlots(InteriorMaterialCategory category, Material instance, bool restore)
    {
        foreach (var entry in cabinSlots)
        {
            if (entry.category != category || !entry.panel) continue;
            var materials = entry.panel.sharedMaterials;
            var current = materials[entry.slot];
            if (current != entry.factory && current != instance)
            {
                Debug.LogError($"Unexpected material on {entry.panel.name} at {entry.slot}", this);
                continue;
            }
            var next = restore ? entry.factory : instance;
            if (current == next) continue;
            materials[entry.slot] = next;
            entry.panel.sharedMaterials = materials;
        }
    }

    sealed class Group
    {
        public bool indexed;
        public MeshRenderer[] targets;
        public Material[] originals;
        public Material instance;
        public InteriorStyle style;
        public Color? tint;
    }

    readonly Dictionary<InteriorMaterialCategory, Group> groups = new();

    public static bool IsSelected
    {
        get
        {
            var data = SelectedCarSession.SelectedCar;
            return data && data.CarPrefab && data.CarPrefab.TryGetComponent<ElantraInterior>(out _);
        }
    }

    void Awake()
    {
        if (cabinSlots != null && cabinSlots.Length > 0)
        {
            BindSlots();
            return;
        }

        var seen = new HashSet<MeshRenderer>();
        void Bind(InteriorMaterialCategory category, params MeshRenderer[] targets)
        {
            var g = new Group { targets = targets, originals = new Material[targets.Length] };
            for (int i = 0; i < targets.Length; i++)
            {
                var r = targets[i];
                if (!r || !r.transform.IsChildOf(transform) || !seen.Add(r) ||
                    r.sharedMaterials.Length != 1 || !r.sharedMaterial)
                {
                    Debug.LogError($"Invalid interior binding for {category}", this);
                    return;
                }
                g.originals[i] = r.sharedMaterial;
            }
            groups.Add(category, g);
        }

        void BindGroup(InteriorMaterialCategory category, MeshRenderer[] renderers, MeshRenderer fallback)
        {
            if (renderers != null && renderers.Length > 0) Bind(category, renderers);
            else Bind(category, fallback);
        }

        BindGroup(InteriorMaterialCategory.Seats, seatRenderers, seats);
        Bind(InteriorMaterialCategory.Dashboard, dashboard);
        BindGroup(InteriorMaterialCategory.DoorPanels, doorRenderers, doors);
        if (singleSteeringRenderer) Bind(InteriorMaterialCategory.Steering, grip);
        else Bind(InteriorMaterialCategory.Steering, grip, gripMain);
        BindGroup(InteriorMaterialCategory.Accents, accentRenderers, accents);
    }

    public List<Renderer> Targets(InteriorMaterialCategory category) =>
        groups.TryGetValue(category, out var g) ? new List<Renderer>(g.targets) : new List<Renderer>();

    public InteriorStyle Style(InteriorMaterialCategory category) =>
        groups.TryGetValue(category, out var g) ? g.style : InteriorStyle.None;

    public bool TryColour(InteriorMaterialCategory category, out Color colour)
    {
        colour = default;
        if (!groups.TryGetValue(category, out var g) || !g.tint.HasValue) return false;
        colour = g.tint.Value;
        return true;
    }

    public void Apply(InteriorMaterialCategory category, InteriorStyle style = InteriorStyle.None, Color? tint = null)
    {
        if (!groups.TryGetValue(category, out var g)) return;
        if (!finishShader || !finishShader.isSupported || !leatherNormal || !suede ||
            !suedeNormal || !carbon || !carbonNormal || !metal || !metalNormal)
        {
            Debug.LogError("Missing or unsupported interior finish resources.", this);
            return;
        }

        if (style != InteriorStyle.None) g.style = style;
        if (g.style == InteriorStyle.None) g.style = InteriorStyle.Leather;
        if (tint.HasValue) g.tint = tint;

        if (!g.instance)
            g.instance = new Material(finishShader) { name = (singleSteeringRenderer ? gameObject.name : "Elantra") + " " + category };
        var m = g.instance;
        void Finish(Texture map, Texture normal, float repeat, float strength, float metallic, float smooth)
        {
            m.SetTexture("_BaseMap", map);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_Repeat", repeat * (projectionScale > 0f ? projectionScale : 1f));
            m.SetFloat("_BumpScale", strength);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
        }
        switch (g.style)
        {
            case InteriorStyle.Leather: Finish(null, leatherNormal, 10f, .32f, 0, .38f); break;
            case InteriorStyle.Alcantara: Finish(suede, suedeNormal, 4f, .34f, 0, .26f); break;
            case InteriorStyle.CarbonFiber: Finish(carbon, carbonNormal, 16f, .22f, .18f, .76f); break;
            case InteriorStyle.BrushedMetal: Finish(metal, metalNormal, 8f, .17f, .8f, .68f); break;
            case InteriorStyle.GlossBlack: Finish(null, null, 1, 0, .05f, .97f); break;
        }
        m.SetColor("_BaseColor", g.tint ?? (g.style == InteriorStyle.GlossBlack
            ? new Color(.015f, .015f, .015f) : Color.gray));
        if (g.indexed) SetSlots(category, m, false);
        else foreach (var target in g.targets) target.sharedMaterial = m;
    }

    public void RestoreFactory()
    {
        foreach (var pair in groups)
        {
            var g = pair.Value;
            if (g.style == InteriorStyle.None) continue;
            if (g.indexed) SetSlots(pair.Key, g.instance, true);
            else
            {
                for (int i = 0; i < g.targets.Length; i++)
                    if (g.targets[i]) g.targets[i].sharedMaterial = g.originals[i];
            }
            g.style = InteriorStyle.None;
            g.tint = null;
        }
    }

    void OnDestroy()
    {
        RestoreFactory();
        foreach (var g in groups.Values)
            if (g.instance) Destroy(g.instance);
    }
}
