using UnityEngine;

public class CarColorUI : MonoBehaviour
{
    public TapToPlace tapToPlace;

    private CarColorChanger GetCarColorChanger()
    {
        GameObject car = tapToPlace.GetPlacedCar();

        if (car == null)
        {
            Debug.Log("No car has been placed yet.");
            return null;
        }

        return car.GetComponent<CarColorChanger>();
    }

    public void Red()
    {
        CarColorChanger changer = GetCarColorChanger();

        if (changer != null)
            changer.SetRed();
    }

    public void Blue()
    {
        CarColorChanger changer = GetCarColorChanger();

        if (changer != null)
            changer.SetBlue();
    }

    public void Green()
    {
        CarColorChanger changer = GetCarColorChanger();

        if (changer != null)
            changer.SetGreen();
    }

    public void Yellow()
    {
        CarColorChanger changer = GetCarColorChanger();

        if (changer != null)
            changer.SetYellow();
    }

    public void Black()
    {
        CarColorChanger changer = GetCarColorChanger();

        if (changer != null)
            changer.SetBlack();
    }

    public void White()
    {
        CarColorChanger changer = GetCarColorChanger();

        if (changer != null)
            changer.SetWhite();
    }

    public void ResetToDefaultPink()
    {
        CarColorChanger changer = GetCarColorChanger();

        if (changer != null)
            changer.ResetToDefaultPink();
    }
}