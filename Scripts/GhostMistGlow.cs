using System.Collections.Generic;
using UnityEngine;

public sealed class GhostMistGlow : MonoBehaviour
{
    [SerializeField] private Color emissionColor = new(0.12f, 0.28f, 0.55f, 1f);
    [SerializeField, Min(0f)] private float emissionIntensity = 1.2f;
    [SerializeField, Min(0f)] private float lightIntensity = 0.35f;
    [SerializeField, Min(0f)] private float lightRange = 6f;
    [SerializeField, Range(0f, 1f)] private float pulseAmount = 0.12f;
    [SerializeField, Min(0.01f)] private float pulseSpeed = 0.45f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private Renderer[] ghostRenderers;
    private Light ghostLight;
    private MaterialPropertyBlock propertyBlock;
    private float pulseOffset;

    private void Awake()
    {
        Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
        List<Renderer> bodyRenderers = new(allRenderers.Length);
        foreach (Renderer candidate in allRenderers)
        {
            if (!IsAppearanceRenderer(candidate.transform))
                bodyRenderers.Add(candidate);
        }

        // 衣装は元の色を保ち、幽霊本体のRendererだけへ青い発光を適用します。
        ghostRenderers = bodyRenderers.ToArray();
        ghostLight = GetComponentInChildren<Light>(true);
        propertyBlock = new MaterialPropertyBlock();
        pulseOffset = Random.Range(0f, Mathf.PI * 2f);

        foreach (Renderer ghostRenderer in ghostRenderers)
        {
            foreach (Material material in ghostRenderer.sharedMaterials)
            {
                if (material != null)
                    material.EnableKeyword("_EMISSION");
            }
        }

        if (ghostLight != null)
        {
            ghostLight.color = new Color(0.48f, 0.58f, 1f, 1f);
            ghostLight.range = lightRange;
            ghostLight.shadows = LightShadows.None;
        }
    }

    private void Update()
    {
        float wave = (Mathf.Sin(Time.time * pulseSpeed + pulseOffset) + 1f) * 0.5f;
        float pulse = Mathf.Lerp(1f - pulseAmount, 1f + pulseAmount, wave);
        Color currentEmission = emissionColor * (emissionIntensity * pulse);

        foreach (Renderer ghostRenderer in ghostRenderers)
        {
            ghostRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(EmissionColorId, currentEmission);
            ghostRenderer.SetPropertyBlock(propertyBlock);
        }

        if (ghostLight != null)
            ghostLight.intensity = lightIntensity * pulse;
    }

    private bool IsAppearanceRenderer(Transform candidate)
    {
        for (Transform current = candidate; current != null && current != transform; current = current.parent)
        {
            if (current.name.Equals("Hand Appearance", System.StringComparison.OrdinalIgnoreCase) ||
                current.name.Equals("Head Appearance", System.StringComparison.OrdinalIgnoreCase) ||
                current.name.Equals("Body Appearance", System.StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
