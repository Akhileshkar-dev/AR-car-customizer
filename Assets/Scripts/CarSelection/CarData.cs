using UnityEngine;

[CreateAssetMenu(
    fileName = "CarData",
    menuName = "AR Car Customizer/Car Data"
)]
public class CarData : ScriptableObject
{
    [SerializeField] private string carName;
    [SerializeField] private Sprite carThumbnail;
    [SerializeField] private GameObject carPrefab;
    [SerializeField] private string customizationSceneName;
    [SerializeField] private float defaultARScale = 0.03f;
    [SerializeField] private bool centerOnFloorHit;
    [SerializeField] private bool isAvailable = true;

    [Header("Customization Capabilities")]
    [SerializeField] private bool supportsBodyColor = true;
    [SerializeField] private bool supportsTextures = true;
    [SerializeField] private bool supportsWheels = true;
    [SerializeField] private bool supportsInterior = true;
    [SerializeField] private bool supportsSpoiler = true;
    [SerializeField] private bool supportsBumpers = true;

    public string CarName => carName;
    public Sprite CarThumbnail => carThumbnail;
    public GameObject CarPrefab => carPrefab;
    public string CustomizationSceneName => customizationSceneName;
    public float DefaultARScale => defaultARScale;
    public bool CenterOnFloorHit => centerOnFloorHit;
    public bool IsAvailable => isAvailable;
    public bool SupportsBodyColor => supportsBodyColor;
    public bool SupportsTextures => supportsTextures;
    public bool SupportsWheels => supportsWheels;
    public bool SupportsInterior => supportsInterior;
    public bool SupportsSpoiler => supportsSpoiler;
    public bool SupportsBumpers => supportsBumpers;
}
