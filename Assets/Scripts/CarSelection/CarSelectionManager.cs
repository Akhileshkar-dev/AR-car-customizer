using UnityEngine;

public class CarSelectionManager : MonoBehaviour
{
    private int currentSelectedCarIndex = -1;

    [Tooltip("Assign the Content transform containing the CarCards")]
    [SerializeField] private Transform contentContainer;

    private void Start()
    {
        InitializeCards();
    }

    private void InitializeCards()
    {
        if (contentContainer == null)
        {
            Debug.LogWarning("CarSelectionManager: Content container is not assigned.");
            return;
        }

        CarSelectionCard[] cards = contentContainer.GetComponentsInChildren<CarSelectionCard>(true);
        
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].Initialize(i, this);
        }
    }

    public void SelectCar(int carIndex)
    {
        currentSelectedCarIndex = carIndex;
        Debug.Log("Selected Car Index: " + currentSelectedCarIndex);
    }
}
