using UnityEngine;
using UnityEngine.UI;

public class CarSelectionCard : MonoBehaviour
{
    [SerializeField] private int carIndex;
    [SerializeField] private Button selectButton;

    private CarSelectionManager manager;
    private UnityEngine.Events.UnityAction onSelectAction;

    public void Initialize(int index, CarSelectionManager managerRef)
    {
        carIndex = index;
        manager = managerRef;
        
        if (selectButton != null)
        {
            if (onSelectAction == null)
            {
                onSelectAction = OnSelectClicked;
            }
            
            selectButton.onClick.RemoveListener(onSelectAction);
            selectButton.onClick.AddListener(onSelectAction);
        }
        else
        {
            Debug.LogWarning($"CarSelectionCard index {carIndex}: SelectButton is not assigned.");
        }
    }

    private void OnSelectClicked()
    {
        if (manager != null)
        {
            manager.SelectCar(carIndex);
        }
    }
}
