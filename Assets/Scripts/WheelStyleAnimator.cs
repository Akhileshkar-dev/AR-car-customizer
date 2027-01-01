
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WheelStyleAnimator : MonoBehaviour
{
    [Header("Animation")]
    public float duration = 0.45f;
    public float moveDistance = 0.2f;

    [Tooltip("Use authored rim materials and finish each squeeze before the latest queued selection.")]
    [SerializeField] private bool fittedRims;
    public bool UsesFittedRims => fittedRims;
    private (Transform[] wheels, Transform parent, string label) pendingStyle;

    // =========================================================
    // PARENTS
    // =========================================================

    private Transform defaultParent;

    private Transform rimStyle1Parent;
    private Transform rimStyle2Parent;
    private Transform rimStyle3Parent;
    private Transform rimStyle4Parent;
    private Transform rimStyle5Parent;

    private Transform currentParent;

    // =========================================================
    // WHEELS
    // =========================================================

    private Transform[] defaultWheels;

    private Transform[] style2Wheels;
    private Transform[] style3Wheels;
    private Transform[] style4Wheels;
    private Transform[] style5Wheels;
    private Transform[] style6Wheels;

    private Transform[] currentWheels;

    private bool isAnimating = false;
    private HondaWheelStyles honda;
    public bool HasCustomWheels => honda ? honda.HasCustomWheels :
        isAnimating || (currentWheels != null && currentWheels != defaultWheels);
    private Coroutine activeAnimationCoroutine;

    private Dictionary<Transform, Vector3> originalPositions =
        new Dictionary<Transform, Vector3>();

    private Dictionary<Transform, Vector3> originalScales =
        new Dictionary<Transform, Vector3>();


    // =========================================================
    // START
    // =========================================================

    private void Awake()
    {
        TryGetComponent(out honda);
    }

    private void Start()
    {
        if (honda) return;
        Debug.Log("========================================");
        Debug.Log("       WHEEL STYLE SYSTEM START");
        Debug.Log("========================================");

        // Find all wheel objects
        FindAllWheels();

        // Initialize isolated rim materials for all 6 styles
        InitializeRimMaterials();

        // Save original positions and scales
        SaveOriginalPositionsAndScales();

        // IMPORTANT:
        // Hide ONLY the replacement rim styles
        // Do NOT hide the default wheels.

        if (rimStyle1Parent != null)
            rimStyle1Parent.gameObject.SetActive(false);

        if (rimStyle2Parent != null)
            rimStyle2Parent.gameObject.SetActive(false);

        if (rimStyle3Parent != null)
            rimStyle3Parent.gameObject.SetActive(false);

        if (rimStyle4Parent != null)
            rimStyle4Parent.gameObject.SetActive(false);

        if (rimStyle5Parent != null)
            rimStyle5Parent.gameObject.SetActive(false);

        // Make sure DEFAULT wheels are visible
        if (defaultParent != null)
        {
            defaultParent.gameObject.SetActive(true);
            SetChildrenActive(defaultParent, true);
            RestoreOriginalScales(defaultWheels);
        }

        // Current wheels & parent = default wheels
        currentWheels = defaultWheels;
        currentParent = defaultParent;

        Debug.Log("DEFAULT WHEELS ACTIVE");
        Debug.Log("ALL REPLACEMENT RIM STYLES HIDDEN");
        Debug.Log("WheelCustomizer: Style 1 selected — Factory Silver");
    }

    // =========================================================
    // FIND ALL WHEELS
    // =========================================================

    private void FindAllWheels()
    {
        defaultParent =
            FindDeepChild(transform, "DefaultWheels");

        Transform rimStylesParent =
            FindDeepChild(transform, "RimStyles");


        // DEFAULT
        if (defaultParent != null)
        {
            defaultWheels =
                GetWheelChildren(defaultParent);

            Debug.Log(
                "DEFAULT WHEELS FOUND = " +
                CountValid(defaultWheels)
            );
        }
        else
        {
            Debug.LogError(
                "DefaultWheels NOT FOUND!"
            );

            defaultWheels = new Transform[4];
        }


        // RIM STYLES
        if (rimStylesParent == null)
        {
            Debug.LogError(
                "RimStyles NOT FOUND!"
            );

            return;
        }


        // STYLE 2
        rimStyle1Parent =
            FindDirectChild(
                rimStylesParent,
                "RimStyle1"
            );

        if (rimStyle1Parent != null)
        {
            style2Wheels =
                GetWheelChildren(
                    rimStyle1Parent
                );
        }


        // STYLE 3
        rimStyle2Parent =
            FindDirectChild(
                rimStylesParent,
                "RimStyle2"
            );

        if (rimStyle2Parent != null)
        {
            style3Wheels =
                GetWheelChildren(
                    rimStyle2Parent
                );
        }


        // STYLE 4
        rimStyle3Parent =
            FindDirectChild(
                rimStylesParent,
                "RimStyle3"
            );

        if (rimStyle3Parent != null)
        {
            style4Wheels =
                GetWheelChildren(
                    rimStyle3Parent
                );
        }


        // STYLE 5
        rimStyle4Parent =
            FindDirectChild(
                rimStylesParent,
                "RimStyle4"
            );

        if (rimStyle4Parent != null)
        {
            style5Wheels =
                GetWheelChildren(
                    rimStyle4Parent
                );
        }


        // STYLE 6
        rimStyle5Parent =
            FindDirectChild(
                rimStylesParent,
                "RimStyle5"
            );

        if (rimStyle5Parent != null)
        {
            style6Wheels =
                GetWheelChildren(
                    rimStyle5Parent
                );
        }


        Debug.Log(
            "STYLE 2 WHEELS = " +
            CountValid(style2Wheels)
        );

        Debug.Log(
            "STYLE 3 WHEELS = " +
            CountValid(style3Wheels)
        );

        Debug.Log(
            "STYLE 4 WHEELS = " +
            CountValid(style4Wheels)
        );

        Debug.Log(
            "STYLE 5 WHEELS = " +
            CountValid(style5Wheels)
        );

        Debug.Log(
            "STYLE 6 WHEELS = " +
            CountValid(style6Wheels)
        );
    }


    // =========================================================
    // GET WHEEL CHILDREN
    // =========================================================

    private Transform[] GetWheelChildren(
        Transform parent)
    {
        Transform[] result =
            new Transform[4];

        if (parent == null)
            return result;

        for (int i = 0;
             i < parent.childCount;
             i++)
        {
            Transform child =
                parent.GetChild(i);

            string name =
                child.name;

            Debug.Log(
                "Wheel found: " +
                parent.name +
                " -> " +
                name
            );


            if (name.Contains("Front_OtherSide"))
            {
                result[1] = child;
            }
            else if (name.Contains("Front"))
            {
                result[0] = child;
            }
            else if (name.Contains("Rear_OtherSide"))
            {
                result[3] = child;
            }
            else if (name.Contains("Rear"))
            {
                result[2] = child;
            }
        }

        return result;
    }


    // =========================================================
    // FIND DEEP CHILD
    // =========================================================

    private Transform FindDeepChild(
        Transform parent,
        string childName)
    {
        if (parent == null)
            return null;

        foreach (Transform child in parent)
        {
            if (child.name == childName)
                return child;

            Transform result =
                FindDeepChild(
                    child,
                    childName
                );

            if (result != null)
                return result;
        }

        return null;
    }


    // =========================================================
    // FIND DIRECT CHILD
    // =========================================================

    private Transform FindDirectChild(
        Transform parent,
        string childName)
    {
        if (parent == null)
            return null;

        for (int i = 0;
             i < parent.childCount;
             i++)
        {
            Transform child =
                parent.GetChild(i);

            if (child.name == childName)
                return child;
        }

        return null;
    }


    // =========================================================
    // SAVE ORIGINAL POSITIONS AND SCALES
    // =========================================================

    private void SaveOriginalPositionsAndScales()
    {
        originalPositions.Clear();
        originalScales.Clear();

        SavePositionsAndScales(defaultWheels);
        SavePositionsAndScales(style2Wheels);
        SavePositionsAndScales(style3Wheels);
        SavePositionsAndScales(style4Wheels);
        SavePositionsAndScales(style5Wheels);
        SavePositionsAndScales(style6Wheels);
    }


    private void SavePositionsAndScales(
        Transform[] wheels)
    {
        if (wheels == null)
            return;

        foreach (Transform wheel in wheels)
        {
            if (wheel == null)
                continue;

            if (!originalPositions.ContainsKey(wheel))
            {
                originalPositions.Add(
                    wheel,
                    wheel.localPosition
                );
            }

            if (!originalScales.ContainsKey(wheel))
            {
                originalScales.Add(
                    wheel,
                    wheel.localScale
                );
            }
        }
    }


    // =========================================================
    // PUBLIC STYLE SELECTION METHODS
    // =========================================================

    public void SelectStyle1()
    {
        if (honda) { honda.Animate(1, duration); return; }
        InitializeRimMaterials();
        Debug.Log("WheelCustomizer: Style 1 selected — Factory Silver");

        ChangeStyle(
            defaultWheels,
            defaultParent,
            "STYLE 1"
        );
    }


    public void SelectStyle2()
    {
        if (honda) { honda.Animate(2, duration); return; }
        InitializeRimMaterials();
        Debug.Log("WheelCustomizer: Style 2 selected — Gunmetal");

        ChangeStyle(
            style2Wheels,
            rimStyle1Parent,
            "STYLE 2"
        );
    }


    public void SelectStyle3()
    {
        if (honda) { honda.Animate(3, duration); return; }
        InitializeRimMaterials();
        Debug.Log("WheelCustomizer: Style 3 selected — Chrome");

        ChangeStyle(
            style3Wheels,
            rimStyle2Parent,
            "STYLE 3"
        );
    }


    public void SelectStyle4()
    {
        if (honda) { honda.Animate(4, duration); return; }
        InitializeRimMaterials();
        Debug.Log("WheelCustomizer: Style 4 selected — Burgundy");

        ChangeStyle(
            style4Wheels,
            rimStyle3Parent,
            "STYLE 4"
        );
    }


    public void SelectStyle5()
    {
        if (honda) { honda.Animate(5, duration); return; }
        InitializeRimMaterials();
        Debug.Log("WheelCustomizer: Style 5 selected — Navy Blue");

        ChangeStyle(
            style5Wheels,
            rimStyle4Parent,
            "STYLE 5"
        );
    }


    public void SelectStyle6()
    {
        if (honda) { honda.Animate(6, duration); return; }
        InitializeRimMaterials();
        Debug.Log("WheelCustomizer: Style 6 selected — Light Silver");

        ChangeStyle(
            style6Wheels,
            rimStyle5Parent,
            "STYLE 6"
        );
    }


    // =========================================================
    // CHANGE STYLE
    // =========================================================

    private void ChangeStyle(
        Transform[] newWheels,
        Transform newParent,
        string styleName)
    {
        if (newParent == null)
        {
            Debug.LogError(
                styleName +
                " PARENT NOT FOUND!"
            );

            return;
        }

        if (newWheels == null ||
            CountValid(newWheels) == 0)
        {
            Debug.LogError(
                styleName +
                " WHEELS NOT FOUND!"
            );

            return;
        }

        if (fittedRims && isAnimating)
        {
            pendingStyle = (newWheels, newParent, styleName);
            return;
        }

        if (newWheels == currentWheels && !isAnimating)
        {
            Debug.Log(
                styleName +
                " ALREADY ACTIVE"
            );

            return;
        }

        // Interrupt any ongoing animation safely before starting new one
        if (activeAnimationCoroutine != null)
        {
            StopCoroutine(activeAnimationCoroutine);
            activeAnimationCoroutine = null;
        }

        activeAnimationCoroutine = StartCoroutine(
            SqueezeChangeStyleRoutine(
                newWheels,
                newParent,
                styleName
            )
        );
    }


    // =========================================================
    // SQUEEZE CHANGE ROUTINE
    // =========================================================

    private IEnumerator SqueezeChangeStyleRoutine(
        Transform[] newWheels,
        Transform newParent,
        string styleName)
    {
        isAnimating = true;

        Debug.Log("SQUEEZE ANIMATION START -> " + styleName);

        Transform[] outgoingWheels = currentWheels;
        Transform outgoingParent = currentParent;

        float halfDuration = Mathf.Max(0.05f, duration * 0.5f);

        // -----------------------------------------------------
        // STEP 1: SQUEEZE IN OUTGOING WHEELS
        // -----------------------------------------------------
        if (outgoingWheels != null && outgoingParent != null && outgoingParent != newParent && outgoingParent.gameObject.activeSelf)
        {
            float elapsed = 0f;

            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / halfDuration);

                // Smooth ease-in curve for squeeze
                float easeInFactor = 1f - (t * t);

                foreach (Transform wheel in outgoingWheels)
                {
                    if (wheel != null)
                    {
                        Vector3 baseScale = GetOriginalScale(wheel);
                        wheel.localScale = baseScale * easeInFactor;
                    }
                }

                yield return null;
            }

            // Ensure outgoing is completely squeezed out
            foreach (Transform wheel in outgoingWheels)
            {
                if (wheel != null)
                {
                    wheel.localScale = Vector3.zero;
                }
            }
        }

        // Hide all wheel parents immediately after squeeze-in completes
        ForceHideEverything();

        // Restore outgoing wheels scale secretly while hidden
        RestoreOriginalScales(outgoingWheels);
        RestoreOriginalPositions(outgoingWheels);

        // -----------------------------------------------------
        // STEP 2: PREPARE AND SQUEEZE OUT INCOMING WHEELS
        // -----------------------------------------------------
        RestoreOriginalPositions(newWheels);

        // Start incoming wheels at zero scale
        foreach (Transform wheel in newWheels)
        {
            if (wheel != null)
            {
                wheel.localScale = Vector3.zero;
            }
        }

        // Activate new parent
        newParent.gameObject.SetActive(true);
        SetChildrenActive(newParent, true);

        float squeezeOutElapsed = 0f;

        while (squeezeOutElapsed < halfDuration)
        {
            squeezeOutElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(squeezeOutElapsed / halfDuration);

            // Smooth ease-out curve for expansion
            float easeOutFactor = 1f - (1f - t) * (1f - t);

            foreach (Transform wheel in newWheels)
            {
                if (wheel != null)
                {
                    Vector3 baseScale = GetOriginalScale(wheel);
                    wheel.localScale = baseScale * easeOutFactor;
                }
            }

            yield return null;
        }

        // -----------------------------------------------------
        // STEP 3: FINAL SAFETY LOCK
        // -----------------------------------------------------
        RestoreOriginalScales(newWheels);
        RestoreOriginalPositions(newWheels);

        currentWheels = newWheels;
        currentParent = newParent;

        // Force cleanup to ensure ONLY new parent is active
        ForceHideEverythingExcept(newParent);
        newParent.gameObject.SetActive(true);
        SetChildrenActive(newParent, true);
        RestoreOriginalScales(currentWheels);
        RestoreOriginalPositions(currentWheels);

        isAnimating = false;
        activeAnimationCoroutine = null;

        Debug.Log("========================================");
        Debug.Log(styleName + " SQUEEZE TRANSITION COMPLETE");
        Debug.Log("========================================");
        if (pendingStyle.parent)
        {
            var next = pendingStyle;
            pendingStyle = default;
            ChangeStyle(next.wheels, next.parent, next.label);
        }
    }


    // =========================================================
    // FORCE HIDE EVERYTHING
    // =========================================================

    private void ForceHideEverything()
    {
        Debug.Log("FORCE HIDING ALL WHEELS");

        Transform[] parents = new Transform[]
        {
            defaultParent,
            rimStyle1Parent,
            rimStyle2Parent,
            rimStyle3Parent,
            rimStyle4Parent,
            rimStyle5Parent
        };

        foreach (Transform parent in parents)
        {
            if (parent != null)
            {
                parent.gameObject.SetActive(false);
                SetChildrenActive(parent, false);
            }
        }
    }


    private void ForceHideEverythingExcept(Transform activeParent)
    {
        Transform[] parents = new Transform[]
        {
            defaultParent,
            rimStyle1Parent,
            rimStyle2Parent,
            rimStyle3Parent,
            rimStyle4Parent,
            rimStyle5Parent
        };

        foreach (Transform parent in parents)
        {
            if (parent != null && parent != activeParent)
            {
                parent.gameObject.SetActive(false);
                SetChildrenActive(parent, false);
            }
        }
    }


    // =========================================================
    // SET CHILDREN ACTIVE
    // =========================================================

    private void SetChildrenActive(
        Transform parent,
        bool active)
    {
        if (parent == null)
            return;

        for (int i = 0;
             i < parent.childCount;
             i++)
        {
            Transform child =
                parent.GetChild(i);

            child.gameObject.SetActive(active);

            SetChildrenActive(
                child,
                active
            );
        }
    }


    // =========================================================
    // SCALE & POSITION HELPERS
    // =========================================================

    private Vector3 GetOriginalScale(Transform wheel)
    {
        if (wheel == null)
            return Vector3.one;

        if (originalScales.ContainsKey(wheel))
        {
            return originalScales[wheel];
        }

        originalScales.Add(wheel, wheel.localScale);
        return wheel.localScale;
    }


    private void RestoreOriginalScales(Transform[] wheels)
    {
        if (wheels == null)
            return;

        foreach (Transform wheel in wheels)
        {
            if (wheel == null)
                continue;

            wheel.localScale = GetOriginalScale(wheel);
        }
    }


    private Vector3 GetOriginalPosition(Transform wheel)
    {
        if (wheel == null)
            return Vector3.zero;

        if (originalPositions.ContainsKey(wheel))
        {
            return originalPositions[wheel];
        }

        originalPositions.Add(wheel, wheel.localPosition);
        return wheel.localPosition;
    }


    private void RestoreOriginalPositions(Transform[] wheels)
    {
        if (wheels == null)
            return;

        foreach (Transform wheel in wheels)
        {
            if (wheel == null)
                continue;

            if (originalPositions.ContainsKey(wheel))
            {
                wheel.localPosition = originalPositions[wheel];
            }
        }
    }


    // =========================================================
    // COUNT VALID
    // =========================================================

    private int CountValid(Transform[] wheels)
    {
        if (wheels == null)
            return 0;

        int count = 0;

        foreach (Transform wheel in wheels)
        {
            if (wheel != null)
                count++;
        }

        return count;
    }


    // =========================================================
    // RESET
    // =========================================================

    public void RestoreDefaultWheelsImmediate()
    {
        if (honda) { honda.Select(1); return; }
        if (fittedRims)
        {
            pendingStyle = default;
            RestoreOriginalScales(style2Wheels);
            RestoreOriginalScales(style3Wheels);
            RestoreOriginalScales(style4Wheels);
            RestoreOriginalScales(style5Wheels);
            RestoreOriginalScales(style6Wheels);
        }
        if (activeAnimationCoroutine != null)
        {
            StopCoroutine(activeAnimationCoroutine);
            activeAnimationCoroutine = null;
        }

        isAnimating = false;
        InitializeRimMaterials();

        ForceHideEverything();
        RestoreOriginalPositions(defaultWheels);
        RestoreOriginalScales(defaultWheels);

        if (defaultParent != null)
        {
            defaultParent.gameObject.SetActive(true);
            SetChildrenActive(defaultParent, true);
        }

        currentWheels = defaultWheels;
        currentParent = defaultParent;

        Debug.Log("WheelStyleAnimator: Restored default Rim Style 1 immediately");
    }

    public void ResetWheelStyle()
    {
        if (fittedRims) { RestoreDefaultWheelsImmediate(); return; }
        if (honda) { honda.Select(1); return; }
        if (activeAnimationCoroutine != null)
        {
            StopCoroutine(activeAnimationCoroutine);
            activeAnimationCoroutine = null;
        }

        isAnimating = false;

        if (defaultParent != null && defaultWheels != null && currentWheels != defaultWheels)
        {
            ChangeStyle(defaultWheels, defaultParent, "DEFAULT RESET");
            return;
        }

        ForceHideEverything();
        RestoreOriginalPositions(defaultWheels);
        RestoreOriginalScales(defaultWheels);

        if (defaultParent != null)
        {
            defaultParent.gameObject.SetActive(true);
            SetChildrenActive(defaultParent, true);
        }

        currentWheels = defaultWheels;
        currentParent = defaultParent;

        Debug.Log("WHEEL RESET -> DEFAULT ONLY");
        Debug.Log("WheelCustomizer: Style 1 selected — Factory Silver");
    }

    // =========================================================
    // RIM MATERIAL ISOLATION & FINISHES
    // =========================================================

    private Material style1Material;
    private Material style2Material;
    private Material style3Material;
    private Material style4Material;
    private Material style5Material;
    private Material style6Material;

    private bool materialsInitialized = false;

    public void InitializeRimMaterials()
    {
        if (honda || fittedRims) return;
        if (materialsInitialized)
            return;

        SetupStyleMaterial(defaultWheels, ref style1Material, new Color(0.92f, 0.93f, 0.95f, 1.0f), 0.85f, 0.80f, "Style 1 (Factory Silver)");
        SetupStyleMaterial(style2Wheels, ref style2Material, new Color(0.22f, 0.24f, 0.27f, 1.0f), 0.85f, 0.75f, "Style 2 (Gunmetal)");
        SetupStyleMaterial(style3Wheels, ref style3Material, new Color(0.98f, 0.98f, 1.0f, 1.0f), 0.98f, 0.95f, "Style 3 (Chrome)");
        SetupStyleMaterial(style4Wheels, ref style4Material, new Color(0.42f, 0.05f, 0.10f, 1.0f), 0.85f, 0.80f, "Style 4 (Burgundy)");
        SetupStyleMaterial(style5Wheels, ref style5Material, new Color(0.05f, 0.12f, 0.35f, 1.0f), 0.85f, 0.80f, "Style 5 (Navy Blue)");
        SetupStyleMaterial(style6Wheels, ref style6Material, new Color(0.68f, 0.70f, 0.73f, 1.0f), 0.75f, 0.70f, "Style 6 (Light Silver)");

        materialsInitialized = true;
    }

    private void SetupStyleMaterial(Transform[] wheels, ref Material targetMat, Color color, float metallic, float smoothness, string debugName)
    {
        if (wheels == null || wheels.Length == 0)
            return;

        Material baseMat = null;
        foreach (Transform wheel in wheels)
        {
            if (wheel == null) continue;
            Renderer[] renderers = wheel.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in renderers)
            {
                if (r == null || r.sharedMaterials == null) continue;
                foreach (Material m in r.sharedMaterials)
                {
                    if (m != null && !IsNonRimMaterial(m))
                    {
                        baseMat = m;
                        break;
                    }
                }
                if (baseMat != null) break;
            }
            if (baseMat != null) break;
        }

        if (baseMat != null)
        {
            targetMat = new Material(baseMat);
            targetMat.name = "Isolated_" + debugName;
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            targetMat = new Material(shader);
            targetMat.name = "Isolated_Fallback_" + debugName;
        }

        ApplyMaterialProperties(targetMat, color, metallic, smoothness);

        foreach (Transform wheel in wheels)
        {
            if (wheel == null) continue;
            Renderer[] renderers = wheel.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                Material[] mats = r.materials;
                bool modified = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && !IsNonRimMaterial(mats[i]))
                    {
                        mats[i] = targetMat;
                        modified = true;
                    }
                }
                if (modified)
                {
                    r.materials = mats;
                }
            }
        }
    }

    private bool IsNonRimMaterial(Material m)
    {
        if (m == null) return true;
        string name = m.name.ToLower();
        if (name.Contains("tire") || name.Contains("tyre") || name.Contains("rubber") ||
            name.Contains("tread") || name.Contains("brake") || name.Contains("disc") ||
            name.Contains("caliper") || name.Contains("body") || name.Contains("glass") ||
            name.Contains("light") || name.Contains("interior"))
        {
            return true;
        }
        return false;
    }

    private void ApplyMaterialProperties(Material mat, Color color, float metallic, float smoothness)
    {
        if (mat == null) return;

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);

        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", metallic);

        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", smoothness);
        else if (mat.HasProperty("_Glossiness"))
            mat.SetFloat("_Glossiness", smoothness);
    }
}
