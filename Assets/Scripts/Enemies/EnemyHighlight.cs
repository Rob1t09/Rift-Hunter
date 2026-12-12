using UnityEngine;

public class EnemyHighlight : MonoBehaviour
{
    private Renderer[] renderers;
    private uint outlineMask;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        outlineMask = RenderingLayerMask.GetMask("Outline_1");

        if (outlineMask == 0)
        {
            Debug.LogWarning("Rendering layer 'Outline_1' was not found. Check Project Settings > Tags and Layers.");
        }
    }

    public void SetHighlighted(bool on)
    {
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;

            if (on)
            {
                r.renderingLayerMask |= outlineMask;
            }
            else
            {
                r.renderingLayerMask &= ~outlineMask;
            }
        }
    }
}