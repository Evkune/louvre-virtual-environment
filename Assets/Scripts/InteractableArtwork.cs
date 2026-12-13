using UnityEngine;

public class InteractableArtwork : MonoBehaviour
{
    public string artworkId;
    public string title;
    public string artist;
    public string year;
    [TextArea(2, 5)]
    public string description;

    public bool IsInspected { get; private set; }

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private Renderer[] renderers;
    private Color[] baseColors;
    private MaterialPropertyBlock propBlock;
    private bool isHighlighted;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        baseColors = new Color[renderers.Length];
        propBlock = new MaterialPropertyBlock();

        for (int i = 0; i < renderers.Length; i++)
        {
            var mat = renderers[i].sharedMaterial;
            if (mat != null && mat.HasProperty(BaseColorId))
            {
                baseColors[i] = mat.GetColor(BaseColorId);
            }
            else
            {
                baseColors[i] = Color.white;
            }
        }
    }

    public void SetHighlighted(bool active)
    {
        if (isHighlighted == active || renderers == null)
        {
            return;
        }

        isHighlighted = active;
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            if (r == null) continue;

            if (active)
            {
                r.GetPropertyBlock(propBlock);
                Color c = baseColors[i];
                Color lifted = new Color(
                    Mathf.Min(1.35f, c.r * 1.18f + 0.10f),
                    Mathf.Min(1.32f, c.g * 1.16f + 0.08f),
                    Mathf.Min(1.22f, c.b * 1.10f + 0.04f),
                    c.a
                );
                propBlock.SetColor(BaseColorId, lifted);
                r.SetPropertyBlock(propBlock);
            }
            else
            {
                r.SetPropertyBlock(null);
            }
        }
    }

    public bool MarkInspected()
    {
        if (IsInspected)
        {
            return false;
        }

        IsInspected = true;
        return true;
    }
}
