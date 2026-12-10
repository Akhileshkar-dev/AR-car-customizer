using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class ElantraNSetupEditor
{
    private const string BaseFolder = "Assets/Models/HyundaiElantraN";
    private const string FbxPath = BaseFolder + "/Source/FINAL_MODEL_2.fbx";
    private const string TexturesFolder = BaseFolder + "/Textures";
    private const string MaterialsFolder = BaseFolder + "/Materials";
    private const string PrefabPath = "Assets/Prefabs/AR_ElantraN_Customizer.prefab";
    private const string R8PrefabPath = "Assets/Prefabs/AR_R8_Customizer.prefab";

    [MenuItem("Tools/Task 03/Setup Elantra N Model and Prefab")]
    public static void RunSetup()
    {
        if (!File.Exists(FbxPath))
        {
            Debug.LogError($"[ElantraNSetup] FBX not found at {FbxPath}");
            return;
        }

        try
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureTextures();
            Dictionary<string, Material> materials = CreateOrUpdateUrpMaterials();
            ConfigureFbxImporter(materials);
            BuildElantraPrefab();
            ValidatePrefab();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ElantraNSetup] Setup failed: {ex}");
        }
    }

    private static void ConfigureTextures()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;

            string fileName = Path.GetFileNameWithoutExtension(path);
            bool isNormal = fileName.EndsWith("_Normal", StringComparison.OrdinalIgnoreCase) ||
                            fileName.EndsWith("_norm", StringComparison.OrdinalIgnoreCase);
            bool isDataMap = fileName.EndsWith("_Material", StringComparison.OrdinalIgnoreCase) ||
                             fileName.EndsWith("_MaterialOpacity", StringComparison.OrdinalIgnoreCase) ||
                             fileName.EndsWith("_Zone_Material", StringComparison.OrdinalIgnoreCase);

            bool changed = false;
            if (ti.isReadable) { ti.isReadable = false; changed = true; }

            TextureImporterType targetType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType != targetType) { ti.textureType = targetType; changed = true; }

            bool targetSrgb = !isNormal && !isDataMap;
            if (ti.sRGBTexture != targetSrgb) { ti.sRGBTexture = targetSrgb; changed = true; }

            TextureImporterPlatformSettings android = ti.GetPlatformTextureSettings("Android");
            int targetMaxSize = (fileName.Contains("EngineA_Normal") || fileName.Contains("Grille7A_Normal")) ? 1024 : 512;
            if (!android.overridden || android.maxTextureSize != targetMaxSize || android.format != TextureImporterFormat.ASTC_6x6)
            {
                android.name = "Android";
                android.overridden = true;
                android.maxTextureSize = targetMaxSize;
                android.format = TextureImporterFormat.ASTC_6x6;
                android.compressionQuality = 50;
                ti.SetPlatformTextureSettings(android);
                changed = true;
            }

            if (changed)
            {
                ti.SaveAndReimport();
            }
        }
        Debug.Log($"[ElantraNSetup] Configured {guids.Length} textures with Android ASTC 6x6 compression.");
    }

    private struct MatSpec
    {
        public string FbxName;
        public string AssetName;
        public string BaseTex;
        public string NormalTex;
        public string EmissiveTex;
        public Color BaseColor;
        public float Metallic;
        public float Smoothness;
        public bool Transparent;
        public bool AlphaClip;
        public bool IsPaint;

        public MatSpec(string fbx, string asset, string baseTex, string normTex, string emTex,
            Color col, float met, float sm, bool transp = false, bool clip = false, bool paint = false)
        {
            FbxName = fbx;
            AssetName = asset;
            BaseTex = baseTex;
            NormalTex = normTex;
            EmissiveTex = emTex;
            BaseColor = col;
            Metallic = met;
            Smoothness = sm;
            Transparent = transp;
            AlphaClip = clip;
            IsPaint = paint;
        }
    }

    private static Dictionary<string, Material> CreateOrUpdateUrpMaterials()
    {
        if (!AssetDatabase.IsValidFolder(MaterialsFolder))
        {
            AssetDatabase.CreateFolder(BaseFolder, "Materials");
        }

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            throw new InvalidOperationException("Universal Render Pipeline/Lit shader not found.");
        }

        var specs = new List<MatSpec>
        {
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022Paint_Material1", "ElantraN_body_color", null, null, null, Color.white, 0.75f, 0.88f, false, false, true),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022Coloured_Material1", "ElantraN_Coloured", "Global_Texture_Coloured_Diffuse.png", null, null, Color.white, 0.25f, 0.65f),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022Base_Material1", "ElantraN_Base", null, null, null, new Color(0.12f, 0.12f, 0.12f, 1f), 0.1f, 0.35f),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022TexturedA_Material1", "ElantraN_TexturedA", "Hyundai_ElantraN_2022_TexturedA_Diffuse.png", null, null, Color.white, 0.05f, 0.35f),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022Carbon1_Material1", "ElantraN_Carbon1", "common_carbon05_black_diff.png", "common_carbon05_norm.png", null, Color.white, 0.2f, 0.7f),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022BadgeA_Material1", "ElantraN_BadgeA", "BadgeA_DiffuseAOSO.png", null, null, Color.white, 0.85f, 0.85f, false, true),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022ManufacturerPlateA_Material1", "ElantraN_ManufacturerPlate", "Hyundai_ElantraN_2022_ManufacturerPlateA_Diffuse.png", null, null, Color.white, 0.1f, 0.45f),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022LightA_Material1", "ElantraN_LightA", "Hyundai_ElantraN_2022_LightA_Diffuse.png", null, "Hyundai_ElantraN_2022_LightA_Emissive.png", Color.white, 0.2f, 0.85f),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022Window_Material1", "ElantraN_Window", null, null, null, new Color(0.08f, 0.10f, 0.13f, 0.38f), 0.1f, 0.92f, true, false),
            new MatSpec("red_glass", "ElantraN_RedGlass", null, null, null, new Color(0.75f, 0.05f, 0.05f, 0.45f), 0.1f, 0.90f, true, false),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022_Wheel2A_3D_3DWheel1A_Materi1", "ElantraN_Wheel1A", "Hyundai_ElantraN_2022_Wheel1A_DiffuseAOSO.png", "Hyundai_ElantraN_2022_Wheel1A_Normal.png", null, Color.white, 0.55f, 0.65f),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022_CallipersCalliperA_Zone_Mat1", "ElantraN_CalliperZone", "CalliperA_Zone_Diff.png", null, null, Color.white, 0.6f, 0.75f),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022_CallipersCalliperBadgeA_Mat1", "ElantraN_CalliperBadge", "CalliperBadgeA_Diffuse.png", null, null, Color.white, 0.3f, 0.6f, false, true),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022InteriorA_Material1", "ElantraN_InteriorA", "Hyundai_ElantraN_2022_InteriorA_DiffuseAOSO.png", "Hyundai_ElantraN_2022_InteriorA_Normal.png", null, Color.white, 0.05f, 0.35f),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022InteriorTillingA_Material1", "ElantraN_InteriorTiling", "Hyundai_ElantraN_2022_InteriorTillingA_DiffuseAOSO.png", "Hyundai_ElantraN_2022_InteriorTillingA_Normal.png", null, Color.white, 0.05f, 0.3f),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022InteriorA_Emmessvei1", "ElantraN_InteriorEmissive", "Hyundai_ElantraN_2022_InteriorA_Emissive.png", null, "Hyundai_ElantraN_2022_InteriorA_Emissive.png", Color.white, 0.0f, 0.6f),
            new MatSpec("H:Hyundai_ElantraNRewardRecycled_2022EngineA_Material1", "ElantraN_EngineA", "Hyundai_ElantraN_2022_EngineA_DiffuseAOSO.png", "Hyundai_ElantraN_2022_EngineA_Normal.png", null, Color.white, 0.4f, 0.5f),
        };

        for (int i = 1; i <= 9; i++)
        {
            specs.Add(new MatSpec(
                $"H:Hyundai_ElantraNRewardRecycled_2022Grille{i}A_Material1",
                $"ElantraN_Grille{i}A",
                $"Hyundai_ElantraN_2022_Grille{i}A_DiffuseAOSO.png",
                $"Hyundai_ElantraN_2022_Grille{i}A_Normal.png",
                null,
                Color.white,
                0.2f,
                0.5f,
                false,
                i == 9));
        }

        var map = new Dictionary<string, Material>(StringComparer.Ordinal);
        foreach (MatSpec spec in specs)
        {
            string matPath = $"{MaterialsFolder}/{spec.AssetName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", spec.BaseColor);
            mat.SetFloat("_Metallic", spec.Metallic);
            mat.SetFloat("_Smoothness", spec.Smoothness);
            mat.enableInstancing = true;

            if (!string.IsNullOrEmpty(spec.BaseTex))
            {
                Texture2D baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{spec.BaseTex}");
                mat.SetTexture("_BaseMap", baseMap);
            }
            if (!string.IsNullOrEmpty(spec.NormalTex))
            {
                Texture2D normMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{spec.NormalTex}");
                mat.SetTexture("_BumpMap", normMap);
                if (normMap != null) mat.EnableKeyword("_NORMALMAP");
            }
            if (!string.IsNullOrEmpty(spec.EmissiveTex))
            {
                Texture2D emMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{spec.EmissiveTex}");
                mat.SetTexture("_EmissionMap", emMap);
                mat.SetColor("_EmissionColor", Color.white);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            if (spec.Transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetInt("_SrcBlend", (int)BlendMode.One);
                mat.SetInt("_DstBlend", (int)BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                if (spec.AlphaClip)
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.35f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.renderQueue = (int)RenderQueue.AlphaTest;
                }
                else
                {
                    mat.SetFloat("_AlphaClip", 0f);
                    mat.DisableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "Opaque");
                    mat.renderQueue = (int)RenderQueue.Geometry;
                }
            }

            EditorUtility.SetDirty(mat);
            map[spec.FbxName] = mat;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[ElantraNSetup] Created/updated {map.Count} URP Lit materials in {MaterialsFolder}.");
        return map;
    }

    private static void ConfigureFbxImporter(Dictionary<string, Material> materials)
    {
        ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (importer == null) throw new InvalidOperationException($"ModelImporter not found for {FbxPath}");

        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.importBlendShapes = false;
        importer.importVisibility = true;
        importer.importCameras = false;
        importer.importLights = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importAnimation = false;
        importer.generateSecondaryUV = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

        foreach (KeyValuePair<string, Material> kv in materials)
        {
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
        }

        importer.SaveAndReimport();
        Debug.Log("[ElantraNSetup] Configured FBX ModelImporter and remapped all 26 URP materials.");
    }

    private static void BuildElantraPrefab()
    {
        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbxAsset == null) throw new InvalidOperationException($"Could not load FBX GameObject at {FbxPath}");

        GameObject r8Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(R8PrefabPath);
        Bounds r8Bounds = ComputeHierarchyBounds(r8Prefab, true);

        GameObject root = new GameObject("AR_ElantraN_Customizer");
        GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
        modelInstance.name = "Hyundai_ElantraN_Model";
        modelInstance.transform.SetParent(root.transform, false);
        modelInstance.transform.localPosition = Vector3.zero;
        modelInstance.transform.localRotation = Quaternion.identity;
        modelInstance.transform.localScale = Vector3.one;

        // Disable hidden engine mesh to save 34,626 triangles
        Transform engine = FindChildContaining(modelInstance.transform, "Engine_Engine_Geo_lodA");
        if (engine != null)
        {
            engine.gameObject.SetActive(false);
        }

        // Measure raw imported bounds and match R8 real-world scale & ground-level pivot
        Bounds rawBounds = ComputeHierarchyBounds(modelInstance, true);
        if (r8Bounds.size.sqrMagnitude > 0.0001f && rawBounds.size.sqrMagnitude > 0.0001f)
        {
            float r8Length = Mathf.Max(r8Bounds.size.x, r8Bounds.size.z);
            float elantraLength = Mathf.Max(rawBounds.size.x, rawBounds.size.z);
            float scaleFactor = r8Length / elantraLength;
            modelInstance.transform.localScale = Vector3.one * scaleFactor;
        }

        // Recompute bounds after scale, then center X/Z and place bottom at Y = 0
        Bounds scaledBounds = ComputeHierarchyBounds(modelInstance, true);
        modelInstance.transform.localPosition = new Vector3(
            -scaledBounds.center.x,
            -scaledBounds.min.y,
            -scaledBounds.center.z);

        // Attach CarColorChanger targeting the dedicated Paint mesh so body color works independently
        Transform paintMesh = FindChildContaining(modelInstance.transform, "Paint_Paint_Geo_lodA");
        if (paintMesh != null)
        {
            Renderer paintRenderer = paintMesh.GetComponent<Renderer>();
            if (paintRenderer != null)
            {
                CarColorChanger colorChanger = root.AddComponent<CarColorChanger>();
                colorChanger.bodyParts = new[] { paintRenderer };
            }
        }

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log($"[ElantraNSetup] Saved prefab at {PrefabPath}");
    }

    [MenuItem("Tools/Task 03/Validate Elantra N Prefab")]
    public static void ValidatePrefab()
    {
        GameObject elantra = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        GameObject r8 = AssetDatabase.LoadAssetAtPath<GameObject>(R8PrefabPath);
        if (elantra == null)
        {
            Debug.LogError($"[ElantraNValidation] Prefab not found at {PrefabPath}");
            return;
        }

        GameObject elantraInstance = (GameObject)PrefabUtility.InstantiatePrefab(elantra);
        try
        {
            int activeTris = 0, inactiveTris = 0;
            var uniqueMats = new HashSet<Material>();
            int missingMatCount = 0;
            foreach (MeshFilter mf in elantraInstance.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                int tris = mf.sharedMesh.triangles.Length / 3;
                if (mf.gameObject.activeInHierarchy) activeTris += tris;
                else inactiveTris += tris;
            }
            foreach (Renderer r in elantraInstance.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null) missingMatCount++;
                    else uniqueMats.Add(m);
                }
            }

            Bounds eBounds = ComputeHierarchyBounds(elantraInstance, true);
            Bounds rBounds = ComputeHierarchyBounds(r8, true);

            Transform fl = FindChildContaining(elantraInstance.transform, "3DWheel Front L");
            Transform fr = FindChildContaining(elantraInstance.transform, "3DWheel Front R");
            Transform rl = FindChildContaining(elantraInstance.transform, "3DWheel Rear L");
            Transform rr = FindChildContaining(elantraInstance.transform, "3DWheel Rear R");
            Transform paint = FindChildContaining(elantraInstance.transform, "Paint_Paint_Geo_lodA");

            Debug.Log(
                $"[ElantraNValidation]\n" +
                $"  Active Tris: {activeTris:N0} | Disabled (Engine) Tris: {inactiveTris:N0} | Unique Materials: {uniqueMats.Count} | Missing Mat Slots: {missingMatCount}\n" +
                $"  Elantra Bounds: center={eBounds.center}, size={eBounds.size}, minY={eBounds.min.y:F4}\n" +
                $"  Audi R8 Bounds: center={rBounds.center}, size={rBounds.size}, minY={rBounds.min.y:F4}\n" +
                $"  Separate Paint Mesh: {(paint != null)} | Wheels FL/FR/RL/RR: {(fl != null)}/{(fr != null)}/{(rl != null)}/{(rr != null)}");
        }
        finally
        {
            if (elantraInstance != null)
            {
                UnityEngine.Object.DestroyImmediate(elantraInstance);
            }
        }
    }

    private static Transform FindChildContaining(Transform parent, string token)
    {
        if (parent == null) return null;
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return t;
        }
        return null;
    }

    private static Bounds ComputeHierarchyBounds(GameObject go, bool activeOnly)
    {
        if (go == null) return new Bounds(Vector3.zero, Vector3.zero);

        GameObject target = go;
        GameObject tempInstance = null;
        if (!go.scene.IsValid())
        {
            tempInstance = PrefabUtility.InstantiatePrefab(go) as GameObject;
            if (tempInstance == null) return new Bounds(Vector3.zero, Vector3.zero);
            target = tempInstance;
        }

        try
        {
            bool has = false;
            Bounds b = new Bounds();
            foreach (Renderer r in target.GetComponentsInChildren<Renderer>(!activeOnly))
            {
                if (activeOnly && !r.gameObject.activeInHierarchy) continue;
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }
        finally
        {
            if (tempInstance != null)
            {
                UnityEngine.Object.DestroyImmediate(tempInstance);
            }
        }
    }
}
