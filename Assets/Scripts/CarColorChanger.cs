using UnityEngine;

public class CarColorChanger : MonoBehaviour
{
    public Renderer[] bodyParts;

    private void ChangeColor(Color newColor)
    {
        if (bodyParts == null || bodyParts.Length == 0)
        {
            Debug.LogError("NO BODY PARTS ASSIGNED!");
            return;
        }

        foreach (Renderer body in bodyParts)
        {
            if (body == null)
                continue;

            foreach (Material mat in body.materials)
            {
                if (mat == null)
                    continue;

                if (mat.name.Contains("body_color"))
                {
                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", newColor);
                    }
                    else if (mat.HasProperty("_Color"))
                    {
                        mat.SetColor("_Color", newColor);
                    }
                }
            }
        }

        Debug.Log("Car body color changed!");
    }

    public Renderer[] tailLights;

    private void SetTailLightsBlack()
    {
        if (tailLights == null || tailLights.Length == 0)
        {
            Debug.LogWarning("No tail lights assigned.");
            return;
        }

        foreach (Renderer tail in tailLights)
        {
            if (tail == null)
                continue;

            foreach (Material mat in tail.materials)
            {
                if (mat == null)
                    continue;

                Color matteBlack = new Color(0.015f, 0.015f, 0.015f);

                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", matteBlack);
                else if (mat.HasProperty("_Color"))
                    mat.SetColor("_Color", matteBlack);
            }
        }
    }

    private Color defaultPinkColor = new Color(0.7843137f, 0.04313725f, 0.172549f);
    private bool hasCachedDefaultColor = false;

    private void CacheDefaultColor()
    {
        if (hasCachedDefaultColor || bodyParts == null) return;
        foreach (Renderer body in bodyParts)
        {
            if (body == null) continue;
            foreach (Material mat in body.materials)
            {
                if (mat != null && mat.name.Contains("body_color"))
                {
                    if (mat.HasProperty("_BaseColor"))
                    {
                        defaultPinkColor = mat.GetColor("_BaseColor");
                        hasCachedDefaultColor = true;
                        return;
                    }
                    else if (mat.HasProperty("_Color"))
                    {
                        defaultPinkColor = mat.GetColor("_Color");
                        hasCachedDefaultColor = true;
                        return;
                    }
                }
            }
        }
    }

    void Awake()
    {
        SetTailLightsBlack();
        CacheDefaultColor();
    }

    public void ResetToDefaultPink()
    {
        CacheDefaultColor();
        ChangeColor(defaultPinkColor);
    }

    public void SetRed()
    {
        ChangeColor(new Color(0.8f, 0.02f, 0.02f));
    }

    public void SetBlue()
    {
        ChangeColor(new Color(0.02f, 0.2f, 0.9f));
    }

    public void SetGreen()
    {
        ChangeColor(new Color(0.02f, 0.65f, 0.08f));
    }

    public void SetYellow()
    {
        ChangeColor(new Color(1f, 0.65f, 0.02f));
    }

    public void SetBlack()
    {
        ChangeColor(new Color(0.02f, 0.02f, 0.02f));
    }

    public void SetWhite()
    {
        ChangeColor(new Color(0.95f, 0.95f, 0.95f));
    }
}