using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CarTextureChanger : MonoBehaviour
{
    [Header("Body References")]
    public CarColorChanger carColorChanger;
    public TapToPlace tapToPlace;

    [Header("Textures")]
    public Texture2D carbonTexture;
    public Texture2D titaniumTexture;
    public Texture2D forgedCarbonTexture;
    public Texture2D matteBlackTexture;
    public Texture2D brushedAluminiumTexture;

    [Header("Normal Maps (Optional)")]
    public Texture2D carbonNormalMap;
    public Texture2D forgedCarbonNormalMap;
    public Texture2D brushedAluminiumNormalMap;

    [Header("UI Thumbnail References (Optional)")]
    public Image originalButtonImage;
    public Image carbonButtonImage;
    public Image titaniumButtonImage;
    public Image forgedCarbonButtonImage;
    public Image matteBlackButtonImage;
    public Image aluminiumButtonImage;

    [System.Serializable]
    public class MaterialProfile
    {
        public string profileName;
        public Texture2D texture;
        public Texture2D normalMap;
        public float bumpScale = 1.0f;
        public Color baseColor = Color.white;
        [Range(0f, 1f)] public float metallic = 0f;
        [Range(0f, 1f)] public float smoothness = 0.5f;
        public Vector2 tiling = new Vector2(1f, 1f);
        public Vector2 offset = Vector2.zero;
    }

    [Header("Material Tuning Profiles — Final Production")]
    public MaterialProfile carbonProfile = new MaterialProfile
    {
        profileName = "Carbon",
        baseColor = new Color(0.22f, 0.22f, 0.24f, 1.0f),
        metallic = 0.14f,
        smoothness = 0.92f,
        bumpScale = 0.95f,
        tiling = new Vector2(12f, 12f)
    };

    public MaterialProfile titaniumProfile = new MaterialProfile
    {
        profileName = "Titanium",
        baseColor = new Color(0.58f, 0.60f, 0.64f, 1.0f),
        metallic = 0.98f,
        smoothness = 0.86f,
        bumpScale = 0.0f,
        tiling = new Vector2(4f, 4f)
    };

    public MaterialProfile forgedCarbonProfile = new MaterialProfile
    {
        profileName = "Forged Carbon",
        baseColor = new Color(0.36f, 0.36f, 0.39f, 1.0f),
        metallic = 0.25f,
        smoothness = 0.95f,
        bumpScale = 1.30f,
        tiling = new Vector2(6f, 6f)
    };

    public MaterialProfile matteBlackProfile = new MaterialProfile
    {
        profileName = "Matte Black",
        texture = null, // Completely smooth black paint (no carbon pattern)
        normalMap = null,
        baseColor = new Color(0.008f, 0.008f, 0.008f, 1.0f),
        metallic = 0.0f,
        smoothness = 0.62f, // Smooth satin/matte black paint body
        bumpScale = 0.0f,
        tiling = new Vector2(1f, 1f)
    };

    public MaterialProfile aluminiumProfile = new MaterialProfile
    {
        profileName = "Brushed Aluminium",
        baseColor = new Color(0.88f, 0.90f, 0.92f, 1.0f),
        metallic = 0.98f,
        smoothness = 0.72f,
        bumpScale = 1.0f,
        tiling = new Vector2(4f, 4f)
    };

    private class OriginalState
    {
        public Texture baseMap;
        public Color baseColor = Color.white;
        public float metallic = 0f;
        public float smoothness = 0.5f;
        public Texture bumpMap;
        public float bumpScale = 1f;
        public Vector2 tiling = Vector2.one;
        public Vector2 offset = Vector2.zero;
        public float specularHighlights = 1f;
        public float environmentReflections = 1f;
        public bool hasNormalKeyword = false;
        public bool hasSaved = false;
    }

    private List<Material> cachedBodyMaterials = new List<Material>();
    private Dictionary<Material, OriginalState> originalStates = new Dictionary<Material, OriginalState>();
    private bool isInitialized = false;

    private static bool IsElantra => SelectedCarSession.HasSelectedCar &&
        SelectedCarSession.SelectedCar.CarPrefab.name == "AR_ElantraN_Customizer";

    private static readonly Color MatteBlack = new Color(0.015f, 0.015f, 0.015f);
    private Dictionary<MaterialProfile, MaterialProfile> elantraProfiles;
    private readonly List<Material> paintSlots = new List<Material>(1);
    private CarColorChanger elantraOwner;
    private Material elantraPaint;
    private Color? tintBeforeFixedFinish;

    private static MaterialProfile ElantraProfile(string name, float repeat, float metal, float smooth,
        string map = null, string normal = null, float strength = 0f)
    {
        return new MaterialProfile
        {
            profileName = name, tiling = Vector2.one * repeat,
            metallic = metal, smoothness = smooth, bumpScale = strength,
            texture = map == null ? null : Resources.Load<Texture2D>("CarTextures/" + map),
            normalMap = normal == null ? null : Resources.Load<Texture2D>("CarTextures/" + normal)
        };
    }

    private void LoadElantraProfiles()
    {
        // Use the existing UI profiles as keys only. Keep Audi's serialized tuning and maps intact.
        elantraProfiles = new Dictionary<MaterialProfile, MaterialProfile>
        {
            [carbonProfile] = ElantraProfile("Carbon", 2f, 0.16f, 0.58f,
                "Fabric004_2K-PNG_Color", "Fabric004_2K_Normal", 0.09f),
            [titaniumProfile] = ElantraProfile("Titanium", 1.5f, 0.82f, 0.68f, "Metal059A_2K-PNG_Color"),
            [forgedCarbonProfile] = ElantraProfile("Forged Carbon", 1.2f, 0.18f, 0.54f, "forged_grey"),
            [matteBlackProfile] = ElantraProfile("Matte Black", 1f, 0f, 0.28f),
            [aluminiumProfile] = ElantraProfile("Brushed Aluminium", 2f, 0.85f, 0.60f,
                "Metal051A_2K-PNG_Color", "Metal051A_2K_Normal", 0.20f)
        };
    }

    private bool BindElantraPaint()
    {
        if (tapToPlace == null) tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        GameObject placed = tapToPlace != null ? tapToPlace.GetPlacedCar() : null;
        CarColorChanger owner = placed != null ? placed.GetComponent<CarColorChanger>() : null;
        if (owner != elantraOwner || owner == null)
        {
            elantraOwner = owner;
            elantraPaint = null;
            tintBeforeFixedFinish = null;
        }

        if (placed == null)
        {
            Debug.LogWarning("CarTextureChanger: Place the Elantra before selecting a finish.");
            return false;
        }

        Renderer body = owner != null && owner.bodyParts?.Length == 1 ? owner.bodyParts[0] : null;
        GameObject prefab = SelectedCarSession.SelectedCar.CarPrefab;
        Renderer[] sourceParts = prefab.GetComponent<CarColorChanger>()?.bodyParts;
        Renderer source = sourceParts?.Length == 1 ? sourceParts[0] : null;
        if (tapToPlace.pointPrefab != prefab || body == null || source == null ||
            !body.transform.IsChildOf(placed.transform) || body.name != source.name ||
            !body.name.Contains("Paint_Paint_Geo_lodA"))
        {
            Debug.LogError("CarTextureChanger: Missing or unexpected Elantra paint renderer.");
            return false;
        }

        // Task 05.1 owns this instance. Never instantiate or replace a material here.
        body.GetSharedMaterials(paintSlots);
        Material paint = paintSlots.Count == 1 ? paintSlots[0] : null;
        Material factory = source.sharedMaterial;
        if (paint == null || factory == null || paint == factory || paint.shader != factory.shader ||
            !paint.name.StartsWith("ElantraN_body_color", System.StringComparison.Ordinal) ||
            !paint.HasProperty("_BumpMap") || !paint.HasProperty("_BumpScale") ||
            !paint.HasProperty("_BaseColor") || !paint.HasProperty("_BaseMap") ||
            !paint.HasProperty("_Metallic") || !paint.HasProperty("_Smoothness") ||
            (elantraPaint != null && paint != elantraPaint))
        {
            Debug.LogError($"CarTextureChanger: Unexpected Elantra paint slot '{paint}'.");
            return false;
        }

        elantraPaint = paint;
        return true;
    }

    // A handled Elantra request must never fall through to the scene Audi, even on failure.
    private static bool HasPrefabExterior => SelectedCarSession.HasSelectedCar &&
        (SelectedCarSession.SelectedCar.CarPrefab.TryGetComponent<HondaExterior>(out _) ||
         SelectedCarSession.SelectedCar.CarPrefab.TryGetComponent<ScorpioSurface>(out _) ||
         SelectedCarSession.SelectedCar.CarPrefab.TryGetComponent<CretaExterior>(out _));

    private bool HandleVehicleSelection(MaterialProfile requested, Image button = null,
        Texture2D overrideTexture = null, Texture2D overrideNormal = null)
    {
        if (!tapToPlace) tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        var placed = tapToPlace ? tapToPlace.GetPlacedCar() : null;
        var scorpio = placed ? placed.GetComponent<ScorpioSurface>() : null;
        var creta = placed ? placed.GetComponent<CretaExterior>() : null;
        var honda = placed ? placed.GetComponent<HondaExterior>() : null;
        if (scorpio || creta || honda)
        {
            HondaExterior.Finish finishId;
            if (requested == null) finishId = HondaExterior.Finish.Original;
            else if (requested == carbonProfile) finishId = HondaExterior.Finish.Carbon;
            else if (requested == titaniumProfile) finishId = HondaExterior.Finish.Titanium;
            else if (requested == forgedCarbonProfile) finishId = HondaExterior.Finish.ForgedCarbon;
            else if (requested == matteBlackProfile) finishId = HondaExterior.Finish.MatteBlack;
            else if (requested == aluminiumProfile) finishId = HondaExterior.Finish.BrushedAluminium;
            else
            {
                Debug.LogError("CarTextureChanger: Unknown vehicle finish.", this);
                return true;
            }
            bool applied = scorpio ? scorpio.Apply(finishId) :
                creta ? creta.Apply(finishId) : honda.Apply(finishId);
            if (applied && button) HighlightSelectedButton(button);
            return true;
        }
        // Never fall through to the scene Audi while awaiting placement.
        if (HasPrefabExterior) return true;
        if (!IsElantra) return false;
        if (!BindElantraPaint()) return true;

        if (requested == null) // Original, including the existing AR Reset sequence.
        {
            tintBeforeFixedFinish = null;
            elantraOwner.ResetToDefaultPink();
            if (button != null) HighlightSelectedButton(button);
            return true;
        }

        if (elantraProfiles == null) LoadElantraProfiles();
        if (!elantraProfiles.TryGetValue(requested, out MaterialProfile finish))
        {
            Debug.LogError("CarTextureChanger: Unknown Elantra finish.");
            return true;
        }

        bool matte = requested == matteBlackProfile;
        Texture2D map = matte ? null : overrideTexture ?? finish.texture;
        Texture2D normal = finish.bumpScale > 0f ? overrideNormal ?? finish.normalMap : null;
        if (!matte && map == null)
        {
            Debug.LogError($"CarTextureChanger: Missing Elantra {finish.profileName} texture.");
            return true;
        }

        Color? fixedTint = requested == carbonProfile ? new Color(.39f, .40f, .41f) :
            requested == forgedCarbonProfile ? new Color(.78f, .79f, .80f) :
            matte ? MatteBlack : (Color?)null;
        Color tint = elantraOwner.SelectedPaintTint ?? tintBeforeFixedFinish ?? elantraPaint.GetColor("_BaseColor");
        tintBeforeFixedFinish = fixedTint.HasValue ? tint : (Color?)null;
        elantraOwner.FixedCarbonTint = requested == carbonProfile || requested == forgedCarbonProfile;
        elantraPaint.SetColor("_BaseColor", fixedTint ?? tint);
        elantraPaint.SetTexture("_BaseMap", map);
        elantraPaint.SetTextureScale("_BaseMap", finish.tiling);
        elantraPaint.SetTextureOffset("_BaseMap", Vector2.zero);
        elantraPaint.SetFloat("_Metallic", finish.metallic);
        elantraPaint.SetFloat("_Smoothness", finish.smoothness);
        elantraPaint.SetTexture("_BumpMap", normal);
        elantraPaint.SetFloat("_BumpScale", normal != null ? finish.bumpScale : 0f);
        if (normal != null) elantraPaint.EnableKeyword("_NORMALMAP");
        else elantraPaint.DisableKeyword("_NORMALMAP");

        if (button != null) HighlightSelectedButton(button);
        Debug.Log($"CarTextureChanger: Elantra {finish.profileName}, map={map}, " +
            $"filter={map?.filterMode}, aniso={map?.anisoLevel}, normal={normal}");
        return true;
    }

    void Start()
    {
        LoadResourcesIfMissing();
        if (!IsElantra && !HasPrefabExterior) InitializeMaterials();
        SetupUIThumbnails();
    }

    private void LoadResourcesIfMissing()
    {
        if (forgedCarbonTexture == null || forgedCarbonTexture.name == "forged carbon")
            forgedCarbonTexture = Resources.Load<Texture2D>("CarTextures/forged_carbon_2k_color");

        if (forgedCarbonNormalMap == null)
            forgedCarbonNormalMap = Resources.Load<Texture2D>("CarTextures/forged_carbon_2k_normal");

        if (carbonNormalMap == null)
            carbonNormalMap = Resources.Load<Texture2D>("CarTextures/Fabric004_2K_Normal");

        if (brushedAluminiumNormalMap == null)
            brushedAluminiumNormalMap = Resources.Load<Texture2D>("CarTextures/Metal051A_2K_Normal");

        if (carbonTexture == null)
            carbonTexture = Resources.Load<Texture2D>("CarTextures/Fabric004_2K-PNG_Color");

        if (titaniumTexture == null)
            titaniumTexture = Resources.Load<Texture2D>("CarTextures/Metal059A_2K-PNG_Color");

        if (brushedAluminiumTexture == null)
            brushedAluminiumTexture = Resources.Load<Texture2D>("CarTextures/Metal051A_2K-PNG_Color");
    }

    private void SetupUIThumbnails()
    {
        try
        {
            // Auto-discover button images if not explicitly assigned
            if (originalButtonImage == null) originalButtonImage = FindButtonImage("OriginalButton");
            if (carbonButtonImage == null) carbonButtonImage = FindButtonImage("CarbonButton");
            if (titaniumButtonImage == null) titaniumButtonImage = FindButtonImage("TitaniumButton");
            if (forgedCarbonButtonImage == null) forgedCarbonButtonImage = FindButtonImage("ForgedCarbonButton");
            if (matteBlackButtonImage == null) matteBlackButtonImage = FindButtonImage("MatteBlackButton");
            if (aluminiumButtonImage == null) aluminiumButtonImage = FindButtonImage("AluminiumButton");

            // Load dedicated 512x512 material preview icons from Resources
            Sprite iconOriginal = Resources.Load<Sprite>("CarTextures/Icons/icon_original");
            Sprite iconCarbon = Resources.Load<Sprite>("CarTextures/Icons/icon_carbon");
            Sprite iconTitanium = Resources.Load<Sprite>("CarTextures/Icons/icon_titanium");
            Sprite iconForgedCarbon = Resources.Load<Sprite>("CarTextures/Icons/icon_forged_carbon");
            Sprite iconMatteBlack = Resources.Load<Sprite>("CarTextures/Icons/icon_matte_black");
            Sprite iconAluminium = Resources.Load<Sprite>("CarTextures/Icons/icon_brushed_aluminium");

            if (originalButtonImage != null)
            {
                if (iconOriginal != null) originalButtonImage.sprite = iconOriginal;
                originalButtonImage.color = Color.white;
                originalButtonImage.preserveAspect = true;
            }
            if (carbonButtonImage != null)
            {
                if (iconCarbon != null) carbonButtonImage.sprite = iconCarbon;
                else if (carbonTexture != null) carbonButtonImage.sprite = CreateSprite(carbonTexture);
                carbonButtonImage.color = Color.white;
                carbonButtonImage.preserveAspect = true;
            }
            if (titaniumButtonImage != null)
            {
                if (iconTitanium != null) titaniumButtonImage.sprite = iconTitanium;
                else if (titaniumTexture != null) titaniumButtonImage.sprite = CreateSprite(titaniumTexture);
                titaniumButtonImage.color = Color.white;
                titaniumButtonImage.preserveAspect = true;
            }
            if (forgedCarbonButtonImage != null)
            {
                if (iconForgedCarbon != null) forgedCarbonButtonImage.sprite = iconForgedCarbon;
                else if (forgedCarbonTexture != null) forgedCarbonButtonImage.sprite = CreateSprite(forgedCarbonTexture);
                forgedCarbonButtonImage.color = Color.white;
                forgedCarbonButtonImage.preserveAspect = true;
            }
            if (matteBlackButtonImage != null)
            {
                if (iconMatteBlack != null) matteBlackButtonImage.sprite = iconMatteBlack;
                matteBlackButtonImage.color = Color.white;
                matteBlackButtonImage.preserveAspect = true;
            }
            if (aluminiumButtonImage != null)
            {
                if (iconAluminium != null) aluminiumButtonImage.sprite = iconAluminium;
                else if (brushedAluminiumTexture != null) aluminiumButtonImage.sprite = CreateSprite(brushedAluminiumTexture);
                aluminiumButtonImage.color = Color.white;
                aluminiumButtonImage.preserveAspect = true;
            }

            Debug.Log($"Texture Icon Binding:\nOriginal -> {(originalButtonImage?.sprite != null ? originalButtonImage.sprite.name : "null")}\nCarbon -> {(carbonButtonImage?.sprite != null ? carbonButtonImage.sprite.name : "null")}\nTitanium -> {(titaniumButtonImage?.sprite != null ? titaniumButtonImage.sprite.name : "null")}\nForged Carbon -> {(forgedCarbonButtonImage?.sprite != null ? forgedCarbonButtonImage.sprite.name : "null")}\nMatte Black -> {(matteBlackButtonImage?.sprite != null ? matteBlackButtonImage.sprite.name : "null")}\nAluminium -> {(aluminiumButtonImage?.sprite != null ? aluminiumButtonImage.sprite.name : "null")}");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("CarTextureChanger: Thumbnail setup notice: " + e.Message);
        }
    }

    private void HighlightSelectedButton(Image selectedBtnImage)
    {
        Image[] allButtonImages = new Image[] {
            originalButtonImage, carbonButtonImage, titaniumButtonImage,
            forgedCarbonButtonImage, matteBlackButtonImage, aluminiumButtonImage
        };

        foreach (Image img in allButtonImages)
        {
            if (img == null) continue;
            if (img == selectedBtnImage)
            {
                img.color = Color.white;
                img.transform.localScale = new Vector3(1.06f, 1.06f, 1.06f);
            }
            else
            {
                img.color = new Color(0.85f, 0.85f, 0.85f, 1.0f);
                img.transform.localScale = Vector3.one;
            }
        }
    }

    private Image FindButtonImage(string buttonName)
    {
        GameObject btnObj = GameObject.Find(buttonName);
        if (btnObj != null)
        {
            return btnObj.GetComponent<Image>();
        }

        Image[] images = Resources.FindObjectsOfTypeAll<Image>();
        foreach (Image img in images)
        {
            if (img != null && img.gameObject != null && img.gameObject.name == buttonName)
            {
                return img;
            }
        }

        return null;
    }

    private Sprite CreateSprite(Texture2D tex)
    {
        if (tex == null) return null;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
    }

    public void ApplyCarbon()
    {
        if (HandleVehicleSelection(carbonProfile, carbonButtonImage)) return;
        carbonProfile.texture = carbonTexture != null ? carbonTexture : Resources.Load<Texture2D>("CarTextures/Fabric004_2K-PNG_Color");
        carbonProfile.normalMap = carbonNormalMap != null ? carbonNormalMap : Resources.Load<Texture2D>("CarTextures/Fabric004_2K_Normal");
        ApplyProfile(carbonProfile);
        HighlightSelectedButton(carbonButtonImage);
    }

    public void ApplyTitanium()
    {
        if (HandleVehicleSelection(titaniumProfile, titaniumButtonImage)) return;
        titaniumProfile.texture = titaniumTexture != null ? titaniumTexture : Resources.Load<Texture2D>("CarTextures/Metal059A_2K-PNG_Color");
        ApplyProfile(titaniumProfile);
        HighlightSelectedButton(titaniumButtonImage);
    }

    public void ApplyForgedCarbon()
    {
        if (HandleVehicleSelection(forgedCarbonProfile, forgedCarbonButtonImage)) return;
        Texture2D col = (forgedCarbonTexture != null && forgedCarbonTexture.name != "forged carbon") ? forgedCarbonTexture : Resources.Load<Texture2D>("CarTextures/forged_carbon_2k_color");
        if (col == null) col = forgedCarbonTexture;
        forgedCarbonProfile.texture = col;
        forgedCarbonProfile.normalMap = forgedCarbonNormalMap != null ? forgedCarbonNormalMap : Resources.Load<Texture2D>("CarTextures/forged_carbon_2k_normal");
        ApplyProfile(forgedCarbonProfile);
        HighlightSelectedButton(forgedCarbonButtonImage);
    }

    public void ApplyMatteBlack()
    {
        if (HandleVehicleSelection(matteBlackProfile, matteBlackButtonImage)) return;
        matteBlackProfile.texture = null; // Smooth solid deep-black paint body (no carbon pattern)
        matteBlackProfile.normalMap = null;
        ApplyProfile(matteBlackProfile);
        HighlightSelectedButton(matteBlackButtonImage);
    }

    public void ApplyBrushedAluminium()
    {
        if (HandleVehicleSelection(aluminiumProfile, aluminiumButtonImage)) return;
        aluminiumProfile.texture = brushedAluminiumTexture != null ? brushedAluminiumTexture : Resources.Load<Texture2D>("CarTextures/Metal051A_2K-PNG_Color");
        aluminiumProfile.normalMap = brushedAluminiumNormalMap != null ? brushedAluminiumNormalMap : Resources.Load<Texture2D>("CarTextures/Metal051A_2K_Normal");
        ApplyProfile(aluminiumProfile);
        HighlightSelectedButton(aluminiumButtonImage);
    }

    public void Original()
    {
        if (HandleVehicleSelection(null, originalButtonImage)) return;
        ApplyOriginal();
        HighlightSelectedButton(originalButtonImage);
    }

    public void ApplyOriginal()
    {
        if (HandleVehicleSelection(null)) return;
        if (!isInitialized || cachedBodyMaterials.Count == 0)
        {
            if (!InitializeMaterials())
            {
                Debug.LogWarning("CarTextureChanger: No body materials available to restore original state.");
                return;
            }
        }

        foreach (Material mat in cachedBodyMaterials)
        {
            if (mat == null || !originalStates.TryGetValue(mat, out OriginalState state)) continue;

            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", state.baseMap);
            if (mat.HasProperty("_MainTex"))
                mat.SetTexture("_MainTex", state.baseMap);

            if (mat.HasProperty("_BumpMap"))
                mat.SetTexture("_BumpMap", state.bumpMap);

            if (mat.HasProperty("_BumpScale"))
                mat.SetFloat("_BumpScale", state.bumpScale);

            if (state.hasNormalKeyword)
                mat.EnableKeyword("_NORMALMAP");
            else
                mat.DisableKeyword("_NORMALMAP");

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", state.baseColor);
            else if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", state.baseColor);

            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", state.metallic);

            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", state.smoothness);
            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", state.smoothness);

            if (mat.HasProperty("_SpecularHighlights"))
                mat.SetFloat("_SpecularHighlights", state.specularHighlights);

            if (mat.HasProperty("_EnvironmentReflections"))
                mat.SetFloat("_EnvironmentReflections", state.environmentReflections);

            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTextureScale("_BaseMap", state.tiling);
                mat.SetTextureOffset("_BaseMap", state.offset);
                mat.SetVector("_BaseMap_ST", new Vector4(state.tiling.x, state.tiling.y, state.offset.x, state.offset.y));
            }
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTextureScale("_MainTex", state.tiling);
                mat.SetTextureOffset("_MainTex", state.offset);
            }
        }

        if (carColorChanger == null) carColorChanger = UnityEngine.Object.FindAnyObjectByType<CarColorChanger>();
        if (carColorChanger != null) carColorChanger.ResetToDefaultPink();

        Debug.Log("Texture restored: Original");
    }

    private GameObject currentPlacedCarTracked;

    private bool InitializeMaterials()
    {
        if (tapToPlace == null)
        {
            tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        }

        CarColorChanger targetColorChanger = carColorChanger;

        if (tapToPlace != null)
        {
            GameObject placedCar = tapToPlace.GetPlacedCar();
            if (placedCar != null)
            {
                if (placedCar.TryGetComponent<HondaExterior>(out _) ||
                    placedCar.TryGetComponent<ScorpioSurface>(out _) ||
                    placedCar.TryGetComponent<CretaExterior>(out _)) return false;
                CarColorChanger placedChanger = placedCar.GetComponent<CarColorChanger>();
                if (placedChanger != null)
                {
                    targetColorChanger = placedChanger;
                    currentPlacedCarTracked = placedCar;
                }
            }
        }

        if (targetColorChanger == null)
        {
            targetColorChanger = UnityEngine.Object.FindAnyObjectByType<CarColorChanger>();
        }

        if (targetColorChanger == null || targetColorChanger.bodyParts == null || targetColorChanger.bodyParts.Length == 0)
        {
            return false;
        }

        cachedBodyMaterials.Clear();
        foreach (Renderer r in targetColorChanger.bodyParts)
        {
            if (r == null) continue;

            Material[] mats = r.materials;
            foreach (Material m in mats)
            {
                if (m == null) continue;
                if (!cachedBodyMaterials.Contains(m))
                {
                    cachedBodyMaterials.Add(m);
                }

                if (!originalStates.ContainsKey(m))
                {
                    OriginalState state = new OriginalState();

                    if (m.HasProperty("_BaseMap"))
                        state.baseMap = m.GetTexture("_BaseMap");
                    else if (m.HasProperty("_MainTex"))
                        state.baseMap = m.GetTexture("_MainTex");

                    if (m.HasProperty("_BaseColor"))
                        state.baseColor = m.GetColor("_BaseColor");
                    else if (m.HasProperty("_Color"))
                        state.baseColor = m.GetColor("_Color");

                    if (m.HasProperty("_Metallic"))
                        state.metallic = m.GetFloat("_Metallic");

                    if (m.HasProperty("_Smoothness"))
                        state.smoothness = m.GetFloat("_Smoothness");
                    else if (m.HasProperty("_Glossiness"))
                        state.smoothness = m.GetFloat("_Glossiness");

                    if (m.HasProperty("_BumpMap"))
                        state.bumpMap = m.GetTexture("_BumpMap");

                    if (m.HasProperty("_BumpScale"))
                        state.bumpScale = m.GetFloat("_BumpScale");

                    state.hasNormalKeyword = m.IsKeywordEnabled("_NORMALMAP");

                    if (m.HasProperty("_BaseMap"))
                    {
                        state.tiling = m.GetTextureScale("_BaseMap");
                        state.offset = m.GetTextureOffset("_BaseMap");
                    }
                    else if (m.HasProperty("_MainTex"))
                    {
                        state.tiling = m.GetTextureScale("_MainTex");
                        state.offset = m.GetTextureOffset("_MainTex");
                    }

                    if (m.HasProperty("_SpecularHighlights"))
                        state.specularHighlights = m.GetFloat("_SpecularHighlights");

                    if (m.HasProperty("_EnvironmentReflections"))
                        state.environmentReflections = m.GetFloat("_EnvironmentReflections");

                    state.hasSaved = true;
                    originalStates[m] = state;
                }
            }
        }

        isInitialized = cachedBodyMaterials.Count > 0;
        return isInitialized;
    }

    public void ApplyProfile(MaterialProfile profile, Texture2D overrideTexture = null, Texture2D overrideNormal = null)
    {
        if (HandleVehicleSelection(profile, null, overrideTexture, overrideNormal)) return;
        if (tapToPlace != null)
        {
            GameObject currentPlacedCar = tapToPlace.GetPlacedCar();
            if (currentPlacedCar != null && currentPlacedCar != currentPlacedCarTracked)
            {
                isInitialized = false;
                cachedBodyMaterials.Clear();
            }
        }

        if (!isInitialized || cachedBodyMaterials.Count == 0)
        {
            if (!InitializeMaterials())
            {
                Debug.LogWarning("CarTextureChanger: No body materials available to apply profile.");
                return;
            }
        }

        Texture2D textureToUse = overrideTexture != null ? overrideTexture : profile.texture;
        Texture2D normalToUse = overrideNormal != null ? overrideNormal : profile.normalMap;

        foreach (Material mat in cachedBodyMaterials)
        {
            if (mat == null) continue;

            if (textureToUse != null)
            {
                if (mat.HasProperty("_BaseMap"))
                    mat.SetTexture("_BaseMap", textureToUse);
                if (mat.HasProperty("_MainTex"))
                    mat.SetTexture("_MainTex", textureToUse);
            }
            else
            {
                if (mat.HasProperty("_BaseMap"))
                    mat.SetTexture("_BaseMap", null);
                if (mat.HasProperty("_MainTex"))
                    mat.SetTexture("_MainTex", null);
            }

            if (normalToUse != null)
            {
                if (mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", normalToUse);
                    mat.SetFloat("_BumpScale", profile.bumpScale);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            else
            {
                if (mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", null);
                    mat.DisableKeyword("_NORMALMAP");
                }
            }

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", profile.baseColor);
            else if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", profile.baseColor);

            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", profile.metallic);

            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", profile.smoothness);
            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", profile.smoothness);

            if (mat.HasProperty("_SpecularHighlights"))
                mat.SetFloat("_SpecularHighlights", 1f);
            if (mat.HasProperty("_EnvironmentReflections"))
                mat.SetFloat("_EnvironmentReflections", 1f);

            mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");

            Vector2 tile = profile.tiling;
            Vector2 off = profile.offset;

            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTextureScale("_BaseMap", tile);
                mat.SetTextureOffset("_BaseMap", off);
                mat.SetVector("_BaseMap_ST", new Vector4(tile.x, tile.y, off.x, off.y));
            }
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTextureScale("_MainTex", tile);
                mat.SetTextureOffset("_MainTex", off);
            }
        }

        Debug.Log("Texture applied: " + profile.profileName);
    }
}



