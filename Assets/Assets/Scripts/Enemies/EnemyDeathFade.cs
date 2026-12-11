using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// fades a dead enemy's body out
// the materials are copied and switched to transparent only when the fade starts so the body looks normal while the death animation plays
// it works on the universal render pipeline lit shaders and a material from any other shader is left alone
// the enemy script adds this when the enemy dies and the delay and fade time come from the enemy config
public class EnemyDeathFade : MonoBehaviour
{
    private float delay;
    private float duration;
    private float timer;
    private bool started;
    private bool shadowsOff;
    private readonly List<Renderer> fadeRenderers = new List<Renderer>();

    // every copy that was made so they can be cleaned up and the ones that can fade have a color to change
    private readonly List<Material> createdMaterials = new List<Material>();
    private readonly List<Material> fadeMaterials = new List<Material>();
    private readonly List<string> colorNames = new List<string>();
    private readonly List<Color> baseColors = new List<Color>();

    public void begin(float delayTime, float fadeTime)
    {
        delay = delayTime;
        duration = fadeTime;
        timer = 0f;
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer < delay)
        {
            return;
        }

        if (!started)
        {
            started = true;
            prepare();
        }

        // how far through the fade it is from 0 to 1
        float t = Mathf.Clamp01((timer - delay) / Mathf.Max(duration, 0.0001f));

        // smooth step eases both ends so the fade starts and finishes gently
        float alpha = Mathf.SmoothStep(1f, 0f, t);

        for (int i = 0; i < fadeMaterials.Count; i++)
        {
            Color c = baseColors[i];
            c.a = baseColors[i].a * alpha;
            fadeMaterials[i].SetColor(colorNames[i], c);
        }

        // a shadow doesn't fade with the body so it is switched off once the body is more than half gone
        if (!shadowsOff && alpha < 0.5f)
        {
            shadowsOff = true;
            for (int r = 0; r < fadeRenderers.Count; r++)
            {
                if (fadeRenderers[r] != null)
                {
                    fadeRenderers[r].shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }
    }

    // copies the materials of every mesh and switches the ones that can fade to transparent
    private void prepare()
    {
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (!(r is MeshRenderer || r is SkinnedMeshRenderer))
            {
                continue;
            }

            fadeRenderers.Add(r);

            // reading the materials makes copies for this renderer alone so other enemies sharing a material aren't touched
            Material[] mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null)
                {
                    continue;
                }

                createdMaterials.Add(mats[i]);
                makeTransparent(mats[i]);
            }
        }
    }

    private void makeTransparent(Material m)
    {
        string colorName = null;
        if (m.HasProperty("_BaseColor"))
        {
            colorName = "_BaseColor";
        }
        else if (m.HasProperty("_Color"))
        {
            colorName = "_Color";
        }

        // only universal render pipeline materials have a surface type to switch
        if (colorName == null || !m.HasProperty("_Surface"))
        {
            return;
        }

        // these are the same changes the material inspector makes when the surface type is set to transparent with alpha blending
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_SrcBlendAlpha"))
        {
            m.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
        }
        if (m.HasProperty("_DstBlendAlpha"))
        {
            m.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
        }
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");

        // alpha clipping would make the body vanish all at once when the alpha crosses the cutoff so it is switched off
        // the texture's own transparent parts still stay invisible because blending uses the texture's alpha
        m.DisableKeyword("_ALPHATEST_ON");
        if (m.HasProperty("_AlphaClip"))
        {
            m.SetFloat("_AlphaClip", 0f);
        }
        m.renderQueue = (int)RenderQueue.Transparent;

        fadeMaterials.Add(m);
        colorNames.Add(colorName);
        baseColors.Add(m.GetColor(colorName));
    }

    private void OnDestroy()
    {
        for (int i = 0; i < createdMaterials.Count; i++)
        {
            if (createdMaterials[i] != null)
            {
                Destroy(createdMaterials[i]);
            }
        }
    }
}
