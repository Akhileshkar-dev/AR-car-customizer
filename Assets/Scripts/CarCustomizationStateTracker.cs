using System.Collections.Generic;
using UnityEngine;

// Scene-local. Read applied values on departure so restoring factory options needs no Reset hook.
internal sealed class CarCustomizationStateTracker
{
    private GameObject observed;
    private readonly List<PaintSlot> paint = new();
    private readonly List<(Renderer renderer, int slot, Color color)> cabinColors = new();
    private readonly List<Material> slots = new();

    private readonly struct PaintSlot
    {
        public readonly Renderer renderer;
        public readonly int index;
        private readonly Color color;
        private readonly Texture map, normal;
        private readonly float metallic, smoothness;

        public PaintSlot(Renderer renderer, int index, Material m)
        {
            this.renderer = renderer;
            this.index = index;
            color = m.color;
            map = m.mainTexture;
            normal = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
            metallic = Read(m, "_Metallic");
            smoothness = Read(m, "_Smoothness");
        }

        private static float Read(Material m, string key) => m.HasProperty(key) ? m.GetFloat(key) : 0f;

        public bool Matches(Material m) =>
            m && m.color == color && m.mainTexture == map &&
            (!m.HasProperty("_BumpMap") || m.GetTexture("_BumpMap") == normal) &&
            Mathf.Approximately(Read(m, "_Metallic"), metallic) &&
            Mathf.Approximately(Read(m, "_Smoothness"), smoothness);
    }

    public void ObservePlacement(GameObject car)
    {
        if (ReferenceEquals(car, observed)) return;
        observed = car;
        paint.Clear();
        cabinColors.Clear();
        slots.Clear();
        if (!car) return;
        // The Audi panel can retain its last selected color while closed after Reset.
        // Compare actual cabin colors instead of treating that UI cache as applied state.
        if (!car.TryGetComponent<ElantraInterior>(out _))
        {
            foreach (var part in car.GetComponentsInChildren<Renderer>(true))
            {
                if (!CarInteriorColorChanger.VerifiedInteriorMeshes.Contains(part.name)) continue;
                part.GetSharedMaterials(slots);
                for (int i = 0; i < slots.Count; i++)
                {
                    var m = slots[i];
                    if (m && (m.HasProperty("_BaseColor") || m.HasProperty("_Color")))
                        cabinColors.Add((part, i, m.color));
                }
            }
        }
        if (car.TryGetComponent<ScorpioSurface>(out var scorpio))
        {
            // Use the authored baseline even when placement and a colour click share a frame.
            foreach (var target in scorpio.Targets)
                paint.Add(new PaintSlot(target.renderer, target.index, scorpio.Factory));
            return;
        }
        var changer = car.GetComponentInChildren<CarColorChanger>(true);
        if (!changer || changer.bodyParts == null) return;
        foreach (var part in changer.bodyParts)
        {
            if (!part || !part.transform.IsChildOf(car.transform)) continue;
            part.GetSharedMaterials(slots);
            for (int i = 0; i < slots.Count; i++)
            {
                var material = slots[i];
                if (material && material.name.Contains("body_color"))
                    paint.Add(new PaintSlot(part, i, material));
            }
        }
        slots.Clear();
    }

    public bool HasChanges(GameObject car, Transform canvas)
    {
        if (!car) return false;
        // Protect a same-frame request before the first placement snapshot.
        if (observed != car || paint.Count == 0) return true;
        foreach (var slot in paint)
        {
            if (!slot.renderer) return true;
            slot.renderer.GetSharedMaterials(slots);
            if (slot.index >= slots.Count || !slot.Matches(slots[slot.index])) return true;
        }

        var data = SelectedCarSession.SelectedCar;
        if (!data || data.SupportsWheels)
        {
            var wheels = car.GetComponentInChildren<WheelStyleAnimator>(true);
            if (wheels && wheels.HasCustomWheels) return true;
        }

        // Audi body selectors live on the panels, which may be closed.
        if (!data || data.SupportsSpoiler)
        {
            var spoiler = canvas.GetComponentInChildren<CarSpoilerCustomizer>(true);
            if (spoiler && spoiler.currentStyleIndex != 0) return true;
        }
        if (!data || data.SupportsBumpers)
        {
            var front = canvas.GetComponentInChildren<CarFrontBumperCustomizer>(true);
            var rear = canvas.GetComponentInChildren<CarRearBumperCustomizer>(true);
            if ((front && front.currentStyleIndex != 0) || (rear && rear.currentStyleIndex != 0)) return true;
        }
        if (data && !data.SupportsInterior) return false;

        var cabin = car.GetComponent<ElantraInterior>();
        foreach (var entry in cabinColors)
        {
            if (!entry.renderer) return true;
            entry.renderer.GetSharedMaterials(slots);
            if (entry.slot >= slots.Count || !slots[entry.slot] || slots[entry.slot].color != entry.color)
                return true;
        }
        var styles = cabin ? null : Object.FindAnyObjectByType<CarInteriorMaterialStyleController>();
        for (var category = InteriorMaterialCategory.Seats; category <= InteriorMaterialCategory.Accents; category++)
        {
            if (cabin)
            {
                if (cabin.Style(category) != InteriorStyle.None || cabin.TryColour(category, out _)) return true;
            }
            else if (styles && styles.GetActiveStyleForCategory(category) != InteriorStyle.None)
                return true;
        }
        return false;
    }
}
