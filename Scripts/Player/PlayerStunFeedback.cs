using UnityEngine;

/// <summary>
/// Displays and plays unmistakable possession feedback while the player is stunned.
/// The visuals and sound are generated at runtime, so every scene gets the feedback
/// without requiring extra prefab or Inspector setup.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerStunFeedback : MonoBehaviour
{
    private const int FlameTextureWidth = 64;
    private const int FlameTextureHeight = 128;

    private AudioSource audioSource;
    private Texture2D flameTexture;
    private float activeUntil;
    private float startedAt;

    public void PlayUntil(float endTime)
    {
        bool wasActive = Time.time < activeUntil;
        activeUntil = Mathf.Max(activeUntil, endTime);

        if (wasActive)
            return;

        startedAt = Time.time;
        if (audioSource != null)
        {
            audioSource.pitch = Random.Range(0.92f, 1.05f);
            audioSource.Play();
        }
    }

    private void Awake()
    {
        flameTexture = CreateFlameTexture();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.clip = CreatePossessionClip();
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0.65f;
    }

    private void Update()
    {
        if (audioSource != null && audioSource.isPlaying && Time.time >= activeUntil)
            audioSource.Stop();
    }

    private void OnDisable()
    {
        if (audioSource != null)
            audioSource.Stop();
    }

    private void OnDestroy()
    {
        if (flameTexture != null)
            Destroy(flameTexture);
        if (audioSource != null && audioSource.clip != null)
            Destroy(audioSource.clip);
    }

    private void OnGUI()
    {
        if (Time.time >= activeUntil || flameTexture == null)
            return;

        float fadeIn = Mathf.Clamp01((Time.time - startedAt) * 7f);
        float fadeOut = Mathf.Clamp01((activeUntil - Time.time) * 5f);
        float alpha = Mathf.Min(fadeIn, fadeOut);
        float time = Time.time;
        Color previousColor = GUI.color;

        DrawSideFlames(true, time, alpha);
        DrawSideFlames(false, time, alpha);
        DrawBottomFlames(time, alpha);

        GUI.color = previousColor;
    }

    private void DrawSideFlames(bool left, float time, float alpha)
    {
        int count = Mathf.Max(4, Mathf.CeilToInt(Screen.height / 150f));
        float spacing = Screen.height / (float)count;

        for (int i = 0; i < count; i++)
        {
            float wave = Mathf.Sin(time * 8f + i * 1.73f);
            float width = Mathf.Lerp(78f, 128f, (wave + 1f) * 0.5f);
            float height = spacing * 1.65f;
            float y = i * spacing - height * 0.22f + wave * 7f;
            float x = left ? -width * 0.18f : Screen.width - width * 0.82f;
            GUI.color = new Color(0.25f, 0.75f, 1f, alpha * (0.6f + 0.2f * wave));
            GUI.DrawTexture(new Rect(x, y, width, height), flameTexture, ScaleMode.StretchToFill, true);
        }
    }

    private void DrawBottomFlames(float time, float alpha)
    {
        int count = Mathf.Max(6, Mathf.CeilToInt(Screen.width / 150f));
        float spacing = Screen.width / (float)count;

        for (int i = 0; i < count; i++)
        {
            float wave = Mathf.Sin(time * 7f + i * 2.11f);
            float width = spacing * 1.35f;
            float height = Mathf.Lerp(80f, 135f, (wave + 1f) * 0.5f);
            float x = i * spacing - width * 0.18f;
            float y = Screen.height - height * 0.83f;
            GUI.color = new Color(0.15f, 0.65f, 1f, alpha * (0.45f + 0.2f * wave));
            GUI.DrawTexture(new Rect(x, y, width, height), flameTexture, ScaleMode.StretchToFill, true);
        }
    }

    private static Texture2D CreateFlameTexture()
    {
        Texture2D texture = new(FlameTextureWidth, FlameTextureHeight, TextureFormat.RGBA32, false)
        {
            name = "Generated Blue Stun Flame",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color[] pixels = new Color[FlameTextureWidth * FlameTextureHeight];
        for (int y = 0; y < FlameTextureHeight; y++)
        {
            float vertical = y / (FlameTextureHeight - 1f);
            float bodyWidth = Mathf.Lerp(0.48f, 0.04f, Mathf.Pow(vertical, 0.72f));
            float sway = Mathf.Sin(vertical * 12f) * vertical * 0.1f;
            for (int x = 0; x < FlameTextureWidth; x++)
            {
                float horizontal = x / (FlameTextureWidth - 1f) - 0.5f - sway;
                float noise = Mathf.PerlinNoise(x * 0.13f, y * 0.1f) * 0.12f;
                float edge = bodyWidth + noise;
                float shape = Mathf.Clamp01((edge - Mathf.Abs(horizontal)) * 12f);
                float baseFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(vertical * 7f));
                float tipFade = Mathf.Clamp01((1f - vertical) * 7f);
                float a = shape * baseFade * tipFade;
                Color outer = new(0.02f, 0.22f, 1f, a * 0.8f);
                Color inner = new(0.35f, 0.95f, 1f, a);
                pixels[y * FlameTextureWidth + x] = Color.Lerp(outer, inner, shape * shape);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static AudioClip CreatePossessionClip()
    {
        const int sampleRate = 22050;
        const float duration = 2.4f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount * 2];
        float filteredNoise = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float pulse = 0.65f + 0.35f * Mathf.Sin(t * Mathf.PI * 1.7f);
            float drone = Mathf.Sin(2f * Mathf.PI * 71f * t + Mathf.Sin(t * 2.1f) * 1.8f);
            float overtone = Mathf.Sin(2f * Mathf.PI * 143f * t + Mathf.Sin(t * 4.3f)) * 0.35f;
            filteredNoise = Mathf.Lerp(filteredNoise, Random.Range(-1f, 1f), 0.025f);
            float whisper = filteredNoise * (0.2f + 0.8f * Mathf.Pow(Mathf.Sin(t * Mathf.PI * 2.6f), 2f));
            float sample = (drone * 0.23f + overtone * 0.12f + whisper * 0.18f) * pulse;
            float pan = Mathf.Sin(t * 3.4f) * 0.35f;
            samples[i * 2] = sample * (1f - pan);
            samples[i * 2 + 1] = sample * (1f + pan);
        }

        AudioClip clip = AudioClip.Create("Generated Possession Stun", sampleCount, 2, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
