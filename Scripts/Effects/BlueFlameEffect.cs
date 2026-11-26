using UnityEngine;

/// <summary>URP対応の青い炎エフェクトを生成します。</summary>
public static class BlueFlameEffect
{
    private static Material flameMaterial;

    public static void Play(Vector3 position, float duration = 1.2f, float scale = 1f)
    {
        GameObject effectObject = new("Blue Flame Effect");
        effectObject.transform.position = position;
        ParticleSystem particles = effectObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.duration = duration;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 1.05f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f * scale, 1.8f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f * scale, 0.65f * scale);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.05f, 0.35f, 1f, 0.9f),
            new Color(0.2f, 0.9f, 1f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 160;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 35f * scale;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)Mathf.RoundToInt(14f * scale))
        });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.28f * scale;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.55f, 1f, 1f), 0f),
                new GradientColorKey(new Color(0.05f, 0.35f, 1f), 0.45f),
                new GradientColorKey(new Color(0.02f, 0.08f, 0.4f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.12f),
                new GradientAlphaKey(0.8f, 0.65f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = gradient;

        ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.25f),
            new Keyframe(0.3f, 1f),
            new Keyframe(1f, 0f)));

        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = true;
        noise.strength = 0.35f * scale;
        noise.frequency = 0.8f;
        noise.scrollSpeed = 0.6f;

        ParticleSystemRenderer particleRenderer =
            effectObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        particleRenderer.material = GetParticleMaterial();

        Light blueLight = effectObject.AddComponent<Light>();
        blueLight.type = LightType.Point;
        blueLight.color = new Color(0.05f, 0.35f, 1f);
        blueLight.intensity = 2.2f * scale;
        blueLight.range = 4f * scale;

        particles.Play();
        Object.Destroy(effectObject, duration + 1.5f);
    }

    public static Material GetParticleMaterial()
    {
        if (flameMaterial != null)
            return flameMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        flameMaterial = new Material(shader)
        {
            name = "Runtime Blue Flame Material",
            hideFlags = HideFlags.HideAndDontSave
        };

        Texture2D texture = CreateSoftCircleTexture();
        if (flameMaterial.HasProperty("_BaseMap"))
            flameMaterial.SetTexture("_BaseMap", texture);
        if (flameMaterial.HasProperty("_MainTex"))
            flameMaterial.SetTexture("_MainTex", texture);
        if (flameMaterial.HasProperty("_Surface"))
            flameMaterial.SetFloat("_Surface", 1f);
        return flameMaterial;
    }

    private static Texture2D CreateSoftCircleTexture()
    {
        const int textureSize = 32;
        Texture2D texture = new(textureSize, textureSize, TextureFormat.RGBA32, false)
        {
            name = "Runtime Blue Flame Particle",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color[] pixels = new Color[textureSize * textureSize];
        Vector2 center = Vector2.one * (textureSize - 1) * 0.5f;
        float radius = textureSize * 0.5f;
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - distance), 1.6f);
                pixels[y * textureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
