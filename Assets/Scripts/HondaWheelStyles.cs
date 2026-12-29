using System.Collections;
using UnityEngine;

// The City FBX packs the four tyres and their shallow wheel faces into one mesh.
// The split mesh retains all tyre triangles in slot 0 and isolates the faces in slot 1.
[DisallowMultipleComponent]
public sealed class HondaWheelStyles : MonoBehaviour
{
    [SerializeField] private MeshFilter wheels;
    [SerializeField] private Mesh split;
    [SerializeField] private Material[] faces;

    private MeshRenderer wheelRenderer;
    private Mesh stock;
    private Material[] original;
    private readonly Material[] replacement = new Material[2];

    private Mesh animated;
    private Vector3[] rest, vertices;
    private Vector2[] factoryUV, styleUV;
    private int[] caps;
    private readonly Vector3[] hubs = new Vector3[4];
    private int current = 1;
    private Coroutine transition;
    public bool HasCustomWheels => transition != null || current != 1;

    // In the split mesh's local space X separates sides and Y separates axles.
    private int Corner(Vector3 point) =>
        (point.x > split.bounds.center.x ? 1 : 0) | (point.y > split.bounds.center.y ? 2 : 0);

    private bool PrepareAnimation()
    {
        if (animated) return true;
        // UV0 maps replacement faces. UV1 preserves the original FBX atlas for Style 1.
        if (!split.isReadable || !split.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1))
        {
            Debug.LogError("Honda wheel animation requires a readable split mesh with factory UVs.", this);
            return false;
        }
        rest = split.vertices;
        vertices = split.vertices;
        factoryUV = split.uv2;
        styleUV = split.uv;
        caps = split.GetTriangles(1);
        int found = 0;
        foreach (int i in caps)
        {
            if ((styleUV[i] - Vector2.one * 0.5f).sqrMagnitude > 0.0001f) continue;
            int corner = Corner(rest[i]);
            hubs[corner] = rest[i];
            found |= 1 << corner;
        }
        if (found != 15)
        {
            Debug.LogError("Expected four independent Honda rim centres.", this);
            return false;
        }
        animated = Instantiate(split);
        animated.MarkDynamic();
        return true;
    }

    public void Animate(int style, float duration)
    {
        if (!Bind() || !Valid(style)) return;
        if (transition != null) Select(current);
        if (style == current) return;
        if (!isActiveAndEnabled || !PrepareAnimation()) { Select(style); return; }
        transition = StartCoroutine(Squeeze(style, Mathf.Max(0.05f, duration * 0.5f)));
    }

    private IEnumerator Squeeze(int style, float half)
    {
        wheels.sharedMesh = animated;
        for (int phase = 0; phase < 2; phase++)
        {
            if (phase == 1) current = style;
            animated.uv = current == 1 ? factoryUV : styleUV;
            replacement[1] = current == 1 ? original[0] : faces[current - 2];
            wheelRenderer.sharedMaterials = replacement;
            float elapsed = 0f;
            while (elapsed < half)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                float scale = phase == 0 ? 1f - t * t : 1f - (1f - t) * (1f - t);
                foreach (int i in caps)
                    vertices[i] = Vector3.LerpUnclamped(hubs[Corner(rest[i])], rest[i], scale);
                animated.SetVertices(vertices, 0, vertices.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
                yield return null;
            }
        }
        transition = null;
        Select(style);
    }

    private void OnDisable()
    {
        if (transition != null && wheels && wheelRenderer) Select(current);
    }

    private void OnDestroy()
    {
        if (animated) Destroy(animated);
    }

    private bool Bind()
    {
        if (stock && wheelRenderer) return true;
        if (!wheels || !wheels.transform.IsChildOf(transform) ||
            !wheels.TryGetComponent(out wheelRenderer) || !wheels.sharedMesh ||
            wheels.sharedMesh.subMeshCount != 1)
        {
            Debug.LogError("Honda wheels require the local factory wheel mesh and renderer.", this);
            return false;
        }

        original = wheelRenderer.sharedMaterials;
        if (original.Length != 1 || !original[0])
        {
            Debug.LogError("Honda factory wheel material is missing or ambiguous.", this);
            return false;
        }

        stock = wheels.sharedMesh;
        replacement[0] = original[0];
        return true;
    }

    private bool Valid(int style)
    {
        if (style == 1 || (split && split.subMeshCount == 2 && split.bounds.Equals(stock.bounds) &&
            faces != null && faces.Length == 5 && style >= 2 && style <= 6 && faces[style - 2])) return true;
        Debug.LogError($"Invalid Honda wheel configuration for style {style}.", this);
        return false;
    }

    public void Select(int style)
    {
        if (!Bind() || !Valid(style)) return;
        if (transition != null) StopCoroutine(transition);
        transition = null;
        current = style;
        if (style == 1)
        {
            wheels.sharedMesh = stock;
            wheelRenderer.sharedMaterials = original;
            return;
        }

        replacement[1] = faces[style - 2];
        wheels.sharedMesh = split;
        wheelRenderer.sharedMaterials = replacement;
    }
}
