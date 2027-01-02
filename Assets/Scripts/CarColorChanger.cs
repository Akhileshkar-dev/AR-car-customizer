using System.Text;
using UnityEngine;

public class CarColorChanger : MonoBehaviour
{
    public Renderer[] bodyParts;
    private HondaExterior honda;
    private CretaExterior creta;
    private ScorpioSurface scorpio;

    [Tooltip("Only bodyParts[0], material slot 0. Requires one renderer with one approved material.")]
    [SerializeField] private bool useSinglePaintSlot;
    [SerializeField] private Material paintMaterial;
    [SerializeField] private Material importedPaintMaterial;
    private Renderer paintRenderer;
    private Material factoryPaint;
    private Material runtimePaint;
    // Keep the user's swatch for the next tintable finish.
    internal Color? SelectedPaintTint { get; private set; }
    internal bool FixedCarbonTint { get; set; }

    private void InitializePaintSlot()
    {
        Renderer body = bodyParts?.Length == 1 ? bodyParts[0] : null;
        if (body == null || !body.transform.IsChildOf(transform) ||
            InteriorAndProtectedMeshes.Contains(body.name) || body.sharedMaterials.Length != 1)
        {
            Debug.LogError($"[CarColorChanger] Vehicle='{name}': expected one local paint renderer with one slot. modifiedSlots=0", this);
            return;
        }

        Material source = body.sharedMaterial;
        if (paintMaterial == null || source == null || (source != paintMaterial && source != importedPaintMaterial) ||
            source.shader != paintMaterial.shader || !source.HasProperty("_BaseColor"))
        {
            Debug.LogError($"[CarColorChanger] Vehicle='{name}': unapproved paint or incompatible shader on '{body.name}' slot0='{source}'. modifiedSlots=0", this);
            return;
        }

        // Bind once before other systems cache renderer materials. Keep the actual
        // factory finish, which can differ from the standalone paint asset.
        paintRenderer = body;
        factoryPaint = source;
        paintRenderer.sharedMaterial = paintMaterial;
        runtimePaint = paintRenderer.material;
        runtimePaint.CopyPropertiesFromMaterial(factoryPaint);
    }

    private void OnDestroy()
    {
        if (runtimePaint == null) return;
        if (paintRenderer != null && paintRenderer.sharedMaterial == runtimePaint)
            paintRenderer.sharedMaterial = factoryPaint;
        Destroy(runtimePaint);
    }

    private void EnsureBodyParts()
    {
        if (useSinglePaintSlot) return;
        if (bodyParts == null || bodyParts.Length == 0)
        {
            bodyParts = GetComponentsInChildren<Renderer>(true);
        }
    }

    // Meshes strictly reserved for interior customization or protected mirror glass
    private static readonly System.Collections.Generic.HashSet<string> InteriorAndProtectedMeshes =
        new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
    {
        "Mesh34", "Mesh35", "Mesh36", "Mesh37", "Mesh38", "Mesh39", "Mesh40", "Mesh78"
    };

    private void ChangeColor(Color newColor)
    {
        if (scorpio)
        {
            scorpio.SetColour(newColor);
            return;
        }
        if (creta)
        {
            creta.SetColour(newColor);
            return;
        }
        if (honda)
        {
            honda.SetColour(newColor);
            return;
        }
        EnsureBodyParts();
        string vehicleName = gameObject != null ? gameObject.name : "<null>";

        if (bodyParts == null || bodyParts.Length == 0)
        {
            Debug.LogError($"[CarColorChanger] Vehicle='{vehicleName}': NO BODY PARTS ASSIGNED! modifiedSlots=0");
            return;
        }

        int modifiedSlotCount = 0;
        int nullRendererCount = 0;
        var diag = new StringBuilder();

        for (int rIndex = 0; rIndex < bodyParts.Length; rIndex++)
        {
            Renderer body = bodyParts[rIndex];
            if (body == null)
            {
                nullRendererCount++;
                diag.Append($"[#{rIndex}: <NULL Renderer>] ");
                continue;
            }

            // Target isolation: NEVER allow exterior color changes to cross-target interior meshes or mirror chrome glass
            if (InteriorAndProtectedMeshes.Contains(body.gameObject.name))
            {
                diag.Append($"[#{rIndex} '{body.gameObject.name}': SKIPPED (Protected/Interior)] ");
                continue;
            }

            Material[] sharedMats = body.sharedMaterials;
            if (sharedMats == null || sharedMats.Length == 0)
            {
                diag.Append($"[#{rIndex} '{body.gameObject.name}': <No Materials>] ");
                continue;
            }

            bool rendererHasBodyColorMat = useSinglePaintSlot && body == paintRenderer &&
                runtimePaint != null && sharedMats.Length == 1 && sharedMats[0] == runtimePaint;
            for (int m = 0; !useSinglePaintSlot && m < sharedMats.Length; m++)
            {
                Material sharedMat = sharedMats[m];
                if (sharedMat != null && sharedMat.name.Contains("body_color"))
                {
                    rendererHasBodyColorMat = true;
                    break;
                }
            }

            Material[] targetMats = !useSinglePaintSlot && rendererHasBodyColorMat ? body.materials : sharedMats;
            diag.Append($"[#{rIndex} '{body.gameObject.name}' (active={body.gameObject.activeInHierarchy}, enabled={body.enabled}): ");

            for (int m = 0; m < targetMats.Length; m++)
            {
                Material mat = targetMats[m];
                if (mat == null)
                {
                    diag.Append($"slot{m}=<NULL Material>; ");
                    continue;
                }

                string shaderName = mat.shader != null ? mat.shader.name : "<NULL Shader>";
                bool hasBaseColor = mat.HasProperty("_BaseColor");
                bool hasColor = mat.HasProperty("_Color");
                bool nameMatches = mat.name.Contains("body_color");
                bool modified = false;

                if (rendererHasBodyColorMat && (useSinglePaintSlot || nameMatches))
                {
                    if (hasBaseColor)
                    {
                        if (useSinglePaintSlot)
                        {
                            SelectedPaintTint = newColor;
                            if (FixedCarbonTint) return;
                        }
                        mat.SetColor("_BaseColor", newColor);
                        modified = true;
                        modifiedSlotCount++;
                    }
                    else if (hasColor)
                    {
                        mat.SetColor("_Color", newColor);
                        modified = true;
                        modifiedSlotCount++;
                    }
                }

                diag.Append($"slot{m}(mat='{mat.name}', shader='{shaderName}', _BaseColor={hasBaseColor}, _Color={hasColor}, match={nameMatches}, modified={modified}); ");
            }

            diag.Append("] ");
        }

        if (nullRendererCount > 0)
        {
            Debug.LogWarning($"[CarColorChanger] Vehicle='{vehicleName}' has {nullRendererCount} unresolved/null renderer reference(s) in bodyParts.");
        }

        if (modifiedSlotCount > 0)
        {
            Debug.Log($"[CarColorChanger] Car body color changed! Vehicle='{vehicleName}', modifiedSlots={modifiedSlotCount}, details={diag}");
        }
        else
        {
            Debug.LogError($"[CarColorChanger] Body color change had NO effect (modifiedSlots=0)! Vehicle='{vehicleName}', bodyPartsCount={bodyParts.Length}, nullRenderers={nullRendererCount}, details={diag}");
        }
    }

    public Renderer[] tailLights;

    private void SetTailLightsBlack()
    {
        if (tailLights == null || tailLights.Length == 0)
        {
            Debug.LogWarning("No tail lights assigned.");
            return;
        }

        foreach (Renderer tail in tailLights)
        {
            if (tail == null)
                continue;

            foreach (Material mat in tail.materials)
            {
                if (mat == null)
                    continue;

                Color matteBlack = new Color(0.015f, 0.015f, 0.015f);

                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", matteBlack);
                else if (mat.HasProperty("_Color"))
                    mat.SetColor("_Color", matteBlack);
            }
        }
    }

    private Color defaultPinkColor = new Color(0.7843137f, 0.04313725f, 0.172549f);
    private bool hasCachedDefaultColor = false;

    private void CacheDefaultColor()
    {
        if (hasCachedDefaultColor) return;
        EnsureBodyParts();
        if (bodyParts == null) return;
        foreach (Renderer body in bodyParts)
        {
            if (body == null) continue;
            if (InteriorAndProtectedMeshes.Contains(body.gameObject.name)) continue;

            foreach (Material mat in body.sharedMaterials)
            {
                if (mat != null && mat.name.Contains("body_color"))
                {
                    if (mat.HasProperty("_BaseColor"))
                    {
                        defaultPinkColor = mat.GetColor("_BaseColor");
                        hasCachedDefaultColor = true;
                        return;
                    }
                    else if (mat.HasProperty("_Color"))
                    {
                        defaultPinkColor = mat.GetColor("_Color");
                        hasCachedDefaultColor = true;
                        return;
                    }
                }
            }
        }
    }

    void Awake()
    {
        if (TryGetComponent(out honda) || TryGetComponent(out creta) || TryGetComponent(out scorpio)) return;
        if (useSinglePaintSlot)
        {
            InitializePaintSlot();
            return;
        }

        SetTailLightsBlack();
        CacheDefaultColor();
    }

    public void ResetToDefaultPink()
    {
        if (scorpio)
        {
            scorpio.RestoreFactory();
            return;
        }
        if (creta)
        {
            creta.RestoreFactory();
            return;
        }
        if (honda)
        {
            honda.Restore();
            return;
        }
        if (useSinglePaintSlot)
        {
            if (paintRenderer == null || runtimePaint == null || factoryPaint == null ||
                paintRenderer.sharedMaterial != runtimePaint)
            {
                Debug.LogError($"[CarColorChanger] Vehicle='{name}': cannot restore unbound paint slot.", this);
                return;
            }

            SelectedPaintTint = null;
            FixedCarbonTint = false;
            runtimePaint.CopyPropertiesFromMaterial(factoryPaint);
            Debug.Log($"[CarColorChanger] Vehicle='{name}': restored factory paint '{factoryPaint.name}' on '{paintRenderer.name}' slot0.", this);
            return;
        }

        CacheDefaultColor();
        ChangeColor(defaultPinkColor);
    }

    public void SetRed()
    {
        ChangeColor(new Color(0.8f, 0.02f, 0.02f));
    }

    public void SetBlue()
    {
        ChangeColor(new Color(0.02f, 0.2f, 0.9f));
    }

    public void SetGreen()
    {
        ChangeColor(new Color(0.02f, 0.65f, 0.08f));
    }

    public void SetYellow()
    {
        ChangeColor(new Color(1f, 0.65f, 0.02f));
    }

    public void SetBlack()
    {
        ChangeColor(new Color(0.02f, 0.02f, 0.02f));
    }

    public void SetWhite()
    {
        ChangeColor(new Color(0.95f, 0.95f, 0.95f));
    }
}
