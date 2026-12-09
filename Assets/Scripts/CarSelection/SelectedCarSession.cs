/// <summary>
/// Holds the vehicle selected in CarSelectionScene across scene transitions to MainScene.
/// </summary>
public static class SelectedCarSession
{
    public static CarData SelectedCar { get; private set; }

    public static bool HasSelectedCar => SelectedCar != null && SelectedCar.CarPrefab != null;

    public static void SetSelectedCar(CarData car)
    {
        SelectedCar = car;
    }

    public static void Clear()
    {
        SelectedCar = null;
    }
}
