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

    public string CarName => carName;
    public Sprite CarThumbnail => carThumbnail;
    public GameObject CarPrefab => carPrefab;
    public string CustomizationSceneName => customizationSceneName;
}
