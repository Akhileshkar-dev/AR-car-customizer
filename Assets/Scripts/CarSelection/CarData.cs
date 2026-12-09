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
    [SerializeField] private bool isAvailable = true;

    public string CarName => carName;
    public Sprite CarThumbnail => carThumbnail;
    public GameObject CarPrefab => carPrefab;
    public string CustomizationSceneName => customizationSceneName;
    public float DefaultARScale => defaultARScale;
    public bool IsAvailable => isAvailable;
}
