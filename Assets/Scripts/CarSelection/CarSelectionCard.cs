using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CarSelectionCard : MonoBehaviour
{
    [SerializeField] private int carIndex;
    [SerializeField] private Button selectButton;
    [SerializeField] private TMP_Text carNameText;
    [SerializeField] private Image carThumbnailImage;
    [SerializeField] private TMP_Text selectButtonText;
    [SerializeField] private Image cardBackgroundImage;

    private static readonly Color AvailableBgColor = new Color(0.067f, 0.094f, 0.153f, 0.85f);
    private static readonly Color SelectedBgColor = new Color(0.110f, 0.250f, 0.460f, 0.96f);
    private static readonly Color ComingSoonBgColor = new Color(0.055f, 0.065f, 0.095f, 0.55f);

    private CarSelectionManager manager;
    private UnityEngine.Events.UnityAction onSelectAction;
    private bool isCarAvailable = false;

    public void Initialize(int index, CarSelectionManager managerRef)
    {
        Initialize(index, null, managerRef);
    }

    public void Initialize(int index, CarData data, CarSelectionManager managerRef)
    {
        carIndex = index;
        manager = managerRef;
        ResolveFallbackReferences();

        isCarAvailable = data != null && data.IsAvailable && data.CarPrefab != null;

        if (selectButton != null)
        {
            if (onSelectAction == null)
            {
                onSelectAction = OnSelectClicked;
            }

            selectButton.onClick.RemoveListener(onSelectAction);
            selectButton.onClick.AddListener(onSelectAction);
            selectButton.interactable = isCarAvailable;
        }
        else
        {
            Debug.LogWarning($"CarSelectionCard index {carIndex}: SelectButton is not assigned.");
        }

        if (isCarAvailable)
        {
            if (carNameText != null)
            {
                carNameText.text = string.IsNullOrEmpty(data.CarName) ? $"Car {index + 1}" : data.CarName;
                carNameText.color = Color.white;
            }

            if (carThumbnailImage != null)
            {
                if (data.CarThumbnail != null)
                {
                    carThumbnailImage.sprite = data.CarThumbnail;
                    carThumbnailImage.color = Color.white;
                }
                else
                {
                    carThumbnailImage.color = new Color(0.12f, 0.17f, 0.26f, 0.92f);
                }
            }

            if (selectButtonText != null)
            {
                selectButtonText.text = "SELECT";
                selectButtonText.color = Color.white;
            }

            if (cardBackgroundImage != null)
            {
                cardBackgroundImage.color = AvailableBgColor;
            }
        }
        else
        {
            if (carNameText != null)
            {
                carNameText.text = "COMING SOON";
                carNameText.color = new Color(0.65f, 0.70f, 0.78f, 0.85f);
            }

            if (carThumbnailImage != null)
            {
                carThumbnailImage.color = new Color(0.08f, 0.10f, 0.14f, 0.65f);
            }

            if (selectButtonText != null)
            {
                selectButtonText.text = "LOCKED";
                selectButtonText.color = new Color(0.60f, 0.64f, 0.72f, 0.75f);
            }

            if (cardBackgroundImage != null)
            {
                cardBackgroundImage.color = ComingSoonBgColor;
            }
        }
    }

    public void SetSelected(bool isSelected)
    {
        if (!isCarAvailable)
            return;

        if (cardBackgroundImage != null)
        {
            cardBackgroundImage.color = isSelected ? SelectedBgColor : AvailableBgColor;
        }

        if (selectButtonText != null)
        {
            selectButtonText.text = isSelected ? "SELECTED" : "SELECT";
        }
    }

    private void ResolveFallbackReferences()
    {
        if (cardBackgroundImage == null)
        {
            cardBackgroundImage = GetComponent<Image>();
        }

        if (carThumbnailImage == null)
        {
            Transform thumbTr = transform.Find("CarThumbnail");
            if (thumbTr != null)
            {
                carThumbnailImage = thumbTr.GetComponent<Image>();
            }
        }

        if (carNameText == null)
        {
            Transform nameTr = transform.Find("CarThumbnail/CarName");
            if (nameTr != null)
            {
                carNameText = nameTr.GetComponent<TMP_Text>();
            }
        }

        if (selectButton == null)
        {
            Transform btnTr = transform.Find("SelectButton");
            if (btnTr != null)
            {
                selectButton = btnTr.GetComponent<Button>();
            }
        }

        if (selectButtonText == null && selectButton != null)
        {
            selectButtonText = selectButton.GetComponentInChildren<TMP_Text>(true);
        }
    }

    private void OnSelectClicked()
    {
        if (!isCarAvailable)
            return;

        if (manager != null)
        {
            manager.SelectCar(carIndex);
        }
    }
}
