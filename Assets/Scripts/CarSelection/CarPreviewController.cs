using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Renders the selected vehicle prefab on an isolated 3D preview stage via a RenderTexture
/// and supports drag-to-rotate inside the CarPreview UI rect without affecting ScrollRects.
/// </summary>
public class CarPreviewController : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("UI Target")]
    [SerializeField] private RawImage previewRawImage;

    [Header("Preview Stage")]
    [SerializeField] private Transform previewStage;
    [SerializeField] private Camera previewCamera;
    [SerializeField] private Light previewLight;

    [Header("Rotation & Framing")]
    [SerializeField] private float dragRotationSpeed = 0.35f;
    [SerializeField] private float idleRotationSpeed = 12f;
    [SerializeField] private float defaultYaw = 155f;
    [SerializeField] private float cameraPitch = 14f;
    [SerializeField] private float framingPadding = 1.25f;

    [Header("RenderTexture")]
    [SerializeField] private int renderTextureSize = 1024;
    [SerializeField] private int fallbackPreviewLayer = 31;

    private RenderTexture previewRT;
    private Transform previewPivot;
    private GameObject currentPreviewInstance;
    private int activePreviewLayer = 31;
    private bool createdStageAtRuntime = false;
    private bool isDragging = false;

    private void Awake()
    {
        EnsurePreviewSetup();
    }

    private void Update()
    {
        if (!isDragging && currentPreviewInstance != null && previewPivot != null)
        {
            previewPivot.Rotate(Vector3.up, idleRotationSpeed * Time.deltaTime, Space.World);
        }
    }

    private void OnDestroy()
    {
        ClearPreview();

        if (previewCamera != null)
        {
            previewCamera.targetTexture = null;
        }

        if (previewRawImage != null)
        {
            previewRawImage.texture = null;
        }

        if (previewRT != null)
        {
            previewRT.Release();
            Destroy(previewRT);
            previewRT = null;
        }

        if (createdStageAtRuntime && previewStage != null)
        {
            Destroy(previewStage.gameObject);
            previewStage = null;
        }
    }

    public void ShowCar(CarData carData)
    {
        EnsurePreviewSetup();
        ClearPreview();

        if (carData == null || carData.CarPrefab == null)
        {
            if (previewRawImage != null)
            {
                previewRawImage.enabled = false;
            }
            return;
        }

        if (previewRawImage != null)
        {
            previewRawImage.enabled = true;
        }

        previewPivot.localRotation = Quaternion.Euler(0f, defaultYaw, 0f);

        currentPreviewInstance = Instantiate(carData.CarPrefab, previewPivot, false);
        currentPreviewInstance.name = $"{carData.CarPrefab.name}_Preview";
        currentPreviewInstance.transform.localPosition = Vector3.zero;
        currentPreviewInstance.transform.localRotation = Quaternion.identity;

        SetLayerRecursive(currentPreviewInstance, activePreviewLayer);
        FramePreviewCamera();
    }

    public void ClearPreview()
    {
        if (currentPreviewInstance != null)
        {
            Destroy(currentPreviewInstance);
            currentPreviewInstance = null;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (previewPivot == null || currentPreviewInstance == null)
            return;

        previewPivot.Rotate(Vector3.up, -eventData.delta.x * dragRotationSpeed, Space.World);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isDragging = false;
    }

    private void EnsurePreviewSetup()
    {
        int namedLayer = LayerMask.NameToLayer("CarPreview");
        activePreviewLayer = namedLayer >= 0 ? namedLayer : fallbackPreviewLayer;

        Camera mainCam = Camera.main;
        if (mainCam != null && mainCam != previewCamera)
        {
            mainCam.cullingMask &= ~(1 << activePreviewLayer);
        }

        if (previewRawImage == null)
        {
            previewRawImage = GetComponent<RawImage>();
        }

        if (previewStage == null)
        {
            GameObject stageObj = new GameObject("CarPreviewStage");
            stageObj.transform.position = new Vector3(0f, 100f, 0f);
            previewStage = stageObj.transform;
            createdStageAtRuntime = true;
        }

        if (previewPivot == null)
        {
            Transform existingPivot = previewStage.Find("PreviewPivot");
            if (existingPivot != null)
            {
                previewPivot = existingPivot;
            }
            else
            {
                GameObject pivotObj = new GameObject("PreviewPivot");
                pivotObj.transform.SetParent(previewStage, false);
                previewPivot = pivotObj.transform;
            }
        }

        if (previewCamera == null)
        {
            previewCamera = previewStage.GetComponentInChildren<Camera>(true);
            if (previewCamera == null)
            {
                GameObject camObj = new GameObject("PreviewCamera");
                camObj.transform.SetParent(previewStage, false);
                previewCamera = camObj.AddComponent<Camera>();
            }
        }

        // Ensure PreviewCamera never carries an AudioListener
        AudioListener listener = previewCamera.GetComponent<AudioListener>();
        if (listener != null)
        {
            Destroy(listener);
        }

        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = new Color(0.05f, 0.06f, 0.09f, 0f);
        previewCamera.fieldOfView = 35f;
        previewCamera.nearClipPlane = 0.05f;
        previewCamera.farClipPlane = 500f;
        previewCamera.cullingMask = 1 << activePreviewLayer;

        if (previewLight == null)
        {
            previewLight = previewStage.GetComponentInChildren<Light>(true);
            if (previewLight == null)
            {
                GameObject lightObj = new GameObject("PreviewKeyLight");
                lightObj.transform.SetParent(previewStage, false);
                lightObj.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
                previewLight = lightObj.AddComponent<Light>();
                previewLight.type = LightType.Directional;
                previewLight.intensity = 1.4f;
                previewLight.color = Color.white;
            }
        }
        previewLight.cullingMask = 1 << activePreviewLayer;

        if (previewRT == null)
        {
            int size = Mathf.Clamp(renderTextureSize, 256, 2048);
            previewRT = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            previewRT.name = "CarSelectionPreviewRT";
            previewRT.antiAliasing = 2;
            previewRT.Create();
        }

        previewCamera.targetTexture = previewRT;

        if (previewRawImage != null)
        {
            previewRawImage.texture = previewRT;
            previewRawImage.color = Color.white;
            previewRawImage.raycastTarget = true;
        }
    }

    private void FramePreviewCamera()
    {
        if (currentPreviewInstance == null || previewCamera == null || previewPivot == null)
            return;

        Renderer[] renderers = currentPreviewInstance.GetComponentsInChildren<Renderer>(false);
        if (renderers == null || renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].enabled)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
        }

        Vector3 centerOffset = bounds.center - previewPivot.position;
        currentPreviewInstance.transform.position -= centerOffset;

        float radius = Mathf.Max(0.5f, bounds.extents.magnitude);
        float halfFovRad = previewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float distance = (radius / Mathf.Sin(halfFovRad)) * framingPadding;

        previewCamera.nearClipPlane = Mathf.Max(0.05f, distance * 0.05f);
        previewCamera.farClipPlane = Mathf.Max(100f, distance * 4f);

        Vector3 viewDir = Quaternion.Euler(cameraPitch, 0f, 0f) * Vector3.back;
        previewCamera.transform.position = previewPivot.position + viewDir * distance;
        previewCamera.transform.LookAt(previewPivot.position, Vector3.up);
    }

    private static void SetLayerRecursive(GameObject obj, int layer)
    {
        if (obj == null)
            return;

        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            if (child != null)
            {
                SetLayerRecursive(child.gameObject, layer);
            }
        }
    }
}
