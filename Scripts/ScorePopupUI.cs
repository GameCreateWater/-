using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>スコア表示と、短時間に連続獲得した際の5段階コンボ演出を行います。</summary>
public sealed class ScorePopupUI : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float displayDuration = 1.2f;
    [SerializeField, Min(0f)] private float riseDistance = 45f;
    [SerializeField, Min(12)] private int fontSize = 26;
    [SerializeField] private Color textColor = new(1f, 0.85f, 0.15f, 1f);

    [Header("Five Stage Chain")]
    [SerializeField, Min(0.1f)] private float comboWindow = 3f;
    [SerializeField] private AudioMixerGroup seMixerGroup;

    private static readonly string[] StageLabels =
    {
        "GOOD!", "GREAT!!", "AMAZING!!!", "FANTASTIC!!!!", "MAX CHAIN!!!!!"
    };

    private static readonly Color[] StageColors =
    {
        new(1f, 0.85f, 0.15f),
        new(0.3f, 1f, 0.45f),
        new(0.2f, 0.8f, 1f),
        new(0.75f, 0.3f, 1f),
        new(1f, 0.2f, 0.65f)
    };

    private readonly List<ScorePopup> popups = new();
    private PlayerController player;
    private GUIStyle popupStyle;
    private AudioSource comboAudio;
    private AudioClip[] comboClips;
    private Texture2D spiritTexture, spiritGlow;
    private float lastPositiveScoreTime = float.NegativeInfinity;
    private float spiritOrbitStart;
    private float spiritBoostStarted, spiritBoostBase;
    private int comboCount;

    private sealed class ScorePopup
    {
        public int Amount;
        public int Stage;
        public int ComboCount;
        public float StartTime;
        public bool TierUp;
    }

    private void Start()
    {
        player = FindFirstObjectByType<PlayerController>();
        if (player != null)
            player.ScoreAdded += ShowPopup;

        comboAudio = gameObject.AddComponent<AudioSource>();
        comboAudio.playOnAwake = false;
        comboAudio.spatialBlend = 0f;
        comboAudio.outputAudioMixerGroup = seMixerGroup;
        comboClips = CreateComboClips();
        CreateSpiritTextures();
    }

    private void ShowPopup(int amount)
    {
        int previousStage = Mathf.Clamp(comboCount, 0, 5);
        int stage = 0;
        if (amount > 0)
        {
            comboCount = Time.unscaledTime - lastPositiveScoreTime <= comboWindow
                ? comboCount + 1
                : 1;
            lastPositiveScoreTime = Time.unscaledTime;
            if (comboCount == 1)
            {
                spiritOrbitStart = Time.unscaledTime;
                spiritBoostBase = 0;
            }
            else
                spiritBoostBase = SpiritPhase(Time.unscaledTime)
                    - (Time.unscaledTime - spiritOrbitStart) * (Mathf.PI * 2 / .85f);
            spiritBoostStarted = Time.unscaledTime;
            stage = Mathf.Clamp(comboCount, 1, 5);
            PlayComboSound(stage);
        }
        else
        {
            comboCount = 0;
            lastPositiveScoreTime = float.NegativeInfinity;
        }

        // Refresh the positive popup in place so rapid scores do not stack text or spirits.
        if (amount > 0)
            popups.RemoveAll(popup => popup.Amount > 0);

        popups.Add(new ScorePopup
        {
            Amount = amount,
            Stage = stage,
            ComboCount = comboCount,
            TierUp = stage > 1 && stage > previousStage,
            StartTime = Time.unscaledTime
        });
    }

    private void Update()
    {
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            if (Time.unscaledTime - popups[i].StartTime >= displayDuration)
                popups.RemoveAt(i);
        }

        if (comboCount > 0 && Time.unscaledTime - lastPositiveScoreTime > comboWindow)
            comboCount = 0;
    }

    private void OnGUI()
    {
        popupStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            font = GameUiTheme.Font,
            wordWrap = false
        };

        for (int i = 0; i < popups.Count; i++)
            DrawPopup(popups[i], i);
    }

    private void DrawPopup(ScorePopup popup, int index)
    {
        float progress = Mathf.Clamp01((Time.unscaledTime - popup.StartTime) / displayDuration);
        float entrance = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress * 7f));
        float y = Screen.height * 0.4f - progress * riseDistance + index * 28f;
        float shake = popup.Stage >= 3 ? (popup.Stage - 2)
            * (1f - SmoothRange(0, .22f, Time.unscaledTime - popup.StartTime)) * 4f : 0f;
        float xOffset = Mathf.Sin(Time.unscaledTime * 35f) * shake;
        float yOffset = Mathf.Cos(Time.unscaledTime * 29f) * shake;

        Color color = popup.Amount < 0
            ? new Color(1f, 0.25f, 0.25f, 1f)
            : StageColors[Mathf.Max(0, popup.Stage - 1)];
        color.a *= 1f - SmoothRange(.45f, 1f, progress);

        int stageSize = popup.Amount > 0 ? popup.Stage * 5 : 0;
        popupStyle.fontSize = Mathf.RoundToInt((fontSize + stageSize) *
                                               Mathf.Lerp(1.45f, 1f, entrance));
        string sign = popup.Amount > 0 ? "+" : string.Empty;
        string message = popup.Amount > 0
            ? $"{StageLabels[popup.Stage - 1]}\n{sign}{popup.Amount}  CHAIN {popup.ComboCount}"
            : $"{popup.Amount}";
        GUIContent content = new(message);
        Vector2 textSize = popupStyle.CalcSize(content);
        // Fit the largest entrance pose and both lines, including three-digit chains.
        float availableWidth = Mathf.Max(40, Screen.width - 240);
        if (textSize.x > availableWidth)
        {
            popupStyle.fontSize = Mathf.Max(1, Mathf.FloorToInt(popupStyle.fontSize * availableWidth / textSize.x));
            textSize = popupStyle.CalcSize(content);
        }
        Vector2 extent = textSize + new Vector2(20, 16);
        Vector2 textCenter = new(Screen.width * .5f + xOffset, y + yOffset + 45);
        textCenter.x = Mathf.Clamp(textCenter.x, extent.x * .5f + 8, Screen.width - extent.x * .5f - 8);
        textCenter.y = Mathf.Clamp(textCenter.y, extent.y * .5f + 8, Screen.height - extent.y * .5f - 8);
        Rect rect = new(textCenter - extent * .5f, extent);

        if (popup.Amount > 0 && Event.current.type == EventType.Repaint)
        {
            DrawSpirits(popup, rect);
        }

        if (popup.Stage >= 2)
        {
            popupStyle.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.8f);
            int outline = Mathf.Min(4, popup.Stage);
            GUI.Label(new Rect(rect.x - outline, rect.y, rect.width, rect.height), message, popupStyle);
            GUI.Label(new Rect(rect.x + outline, rect.y, rect.width, rect.height), message, popupStyle);
            GUI.Label(new Rect(rect.x, rect.y - outline, rect.width, rect.height), message, popupStyle);
            GUI.Label(new Rect(rect.x, rect.y + outline, rect.width, rect.height), message, popupStyle);
        }

        popupStyle.normal.textColor = color;
        GUI.Label(rect, message, popupStyle);
    }

    private void DrawSpirits(ScorePopup popup, Rect textRect)
    {
        if (spiritTexture == null || spiritGlow == null)
            return;

        float age = Time.unscaledTime - popup.StartTime;
        float fade = Mathf.SmoothStep(0, 1, age / .1f)
            * (1 - SmoothRange(.5f, 1f, age / displayDuration));
        int count = popup.Stage >= 5 ? 4 : popup.Stage >= 4 ? 3 : popup.Stage >= 2 ? 2 : 1;
        Color previousColor = GUI.color;
        Matrix4x4 previousMatrix = GUI.matrix;
        for (int i = 0; i < count; i++)
        {
            // Keep orbit time across score updates so repeated hits do not restart the lap.
            float phase = SpiritPhase(Time.unscaledTime) + i * Mathf.PI * 2 / count;
            float size = (48 + popup.Stage * 4) * (1 + .2f * (1 - SmoothRange(0, .2f, age)));
            Vector2 center = SpiritOrbitPosition(textRect, phase);
            DrawSpiritSparks(popup, textRect, i, count, age, fade);

            // The trail follows the same orbit, including the top and bottom of the text.
            for (int trail = 16; trail >= 1; trail--)
            {
                Vector2 tail = SpiritOrbitPosition(textRect, phase - trail * .055f);
                float strength = 1 - trail / 17f;
                float diameter = size * (.18f + strength * .6f);
                GUI.color = new Color(.12f, .75f, 1, fade * strength * .7f);
                GUI.DrawTexture(new Rect(tail.x - diameter * .5f, tail.y - diameter * .5f,
                    diameter, diameter), spiritGlow);
                Vector2 next = SpiritOrbitPosition(textRect, phase - (trail - 1) * .055f);
                DrawSpiritLine(tail, next, 1 + strength * 2,
                    new Color(.45f, .95f, 1, fade * strength * .6f));
            }

            GUI.color = new Color(.1f, .7f, 1, fade * .8f);
            GUI.DrawTexture(new Rect(center.x - size * .8f, center.y - size * .7f,
                size * 1.6f, size * 1.6f), spiritGlow);
            Vector2 tangent = SpiritOrbitPosition(textRect, phase + .01f) - center;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg - 90, center);
            GUI.color = new Color(1, 1, 1, fade);
            GUI.DrawTexture(new Rect(center.x - size * .4f, center.y - size * .5f,
                size * .8f, size), spiritTexture);
            GUI.matrix = previousMatrix;

        }
        GUI.color = previousColor;
    }

    private float SpiritPhase(float time) => (time - spiritOrbitStart) * (Mathf.PI * 2 / .85f)
        + spiritBoostBase + 1.1f * (1 - Mathf.Exp(-Mathf.Max(0, time - spiritBoostStarted) / .13f));

    private void DrawSpiritSparks(ScorePopup popup, Rect rect, int spirit, int count, float age, float fade)
    {
        float interval = Mathf.Lerp(.085f, .04f, (popup.Stage - 1) / 4f);
        float orbitTime = Time.unscaledTime - spiritOrbitStart;
        int newest = Mathf.FloorToInt(orbitTime / interval);
        // Sample recent emissions at their birth positions: sparks leave the orbit and fade.
        for (int n = 0; n < 12; n++)
        {
            int emission = newest - n;
            if (emission < 0) continue;
            float born = spiritOrbitStart + emission * interval;
            float sparkAge = Time.unscaledTime - born;
            float phase = SpiritPhase(born) + spirit * Mathf.PI * 2 / count - .16f;
            DrawSpiritSpark(rect, phase, sparkAge, popup.Stage, emission + spirit * 31,
                false, fade);
        }

        // Every score sprays sparks from the spirits; a tier change has a wider, stronger burst.
        int burstCount = 3 + popup.Stage + (popup.TierUp ? 4 : 0);
        float hitPhase = SpiritPhase(popup.StartTime) + spirit * Mathf.PI * 2 / count;
        for (int n = 0; n < burstCount; n++)
            DrawSpiritSpark(rect, hitPhase + n * .035f, age, popup.Stage,
                n * 7 + spirit * 31, true, fade * (popup.TierUp ? 1 : .75f));
    }

    private void DrawSpiritSpark(Rect rect, float phase, float age, int stage, int seed, bool burst, float fade)
    {
        float variation = Mathf.Repeat(Mathf.Sin(seed * 12.9898f + 1.7f) * 43758.5453f, 1);
        float lifetime = (burst ? .36f : .3f) + variation * .13f;
        if (age < 0 || age >= lifetime) return;
        Vector2 origin = SpiritOrbitPosition(rect, phase);
        Vector2 outward = (origin - rect.center).normalized;
        Vector2 tangent = (SpiritOrbitPosition(rect, phase + .01f) - origin).normalized;
        Vector2 direction = (outward * (burst ? 1.2f : .8f)
            + tangent * (variation - .8f)).normalized;
        float speed = (burst ? 120 : 65) + variation * 90 + stage * 8;
        Vector2 position = origin + direction * speed * age + outward * age * age * 55;
        // Let decoration escape outward without drawing over the text's two-line rectangle.
        Rect exclusion = new(rect.x - 7, rect.y - 7, rect.width + 14, rect.height + 14);
        if (exclusion.Contains(position)) return;
        float alpha = fade * (1 - SmoothRange(.1f, lifetime, age)) * Mathf.Clamp01(age / .025f);
        Color tint = stage >= 4 && seed % 3 == 0 ? new Color(1,.8f,.32f,alpha)
            : stage >= 3 && seed % 2 == 0 ? new Color(.88f,1,1,alpha) : new Color(.2f,.85f,1,alpha);
        float length = (burst ? 8 : 4) + variation * 7;
        Vector2 end = position + direction * length * (1 - age / lifetime);
        Color previousColor = GUI.color;
        GUI.color = new Color(tint.r,tint.g,tint.b,alpha * .45f);
        GUI.DrawTexture(new Rect(position.x-8,position.y-8,16,16),spiritGlow);
        DrawSpiritLine(position, end, burst ? 2 : 1.5f, tint);
        if (stage >= 3)
        {
            DrawSpiritLine(position, Vector2.Lerp(position,end,.45f),1,new Color(1,1,1,alpha));
        }
        GUI.color = previousColor;
    }

    private static void DrawSpiritLine(Vector2 from, Vector2 to, float width, Color color)
    {
        Matrix4x4 matrix = GUI.matrix;
        Color previousColor = GUI.color;
        Vector2 delta = to - from;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
        GUI.color = color;
        GUI.DrawTexture(new Rect(from.x, from.y - width * .5f, delta.magnitude, width), Texture2D.whiteTexture);
        GUI.matrix = matrix;
        GUI.color = previousColor;
    }

    private static Vector2 SpiritOrbitPosition(Rect textRect, float phase) => textRect.center
        + new Vector2(Mathf.Cos(phase) * (textRect.width * .5f + 34),
            Mathf.Sin(phase) * (textRect.height * .5f + 32));

    private void CreateSpiritTextures()
    {
        // A small antialiased UI flame, generated once. No scene or shared asset changes.
        const int size = 96;
        spiritTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { name = "Combo spirit", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        spiritGlow = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { name = "Combo spirit glow", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        Vector2[] control =
        {
            new(.5f,.07f), new(.22f,.14f), new(.1f,.34f), new(.16f,.53f),
            new(.35f,.72f), new(.31f,.94f), new(.65f,.77f), new(.7f,.62f),
            new(.88f,.46f), new(.87f,.28f), new(.74f,.13f)
        };
        Vector2[] outline = new Vector2[control.Length * 6];
        for (int i = 0; i < outline.Length; i++)
        {
            int k = i / 6, n = control.Length;
            float t = i % 6 / 6f;
            Vector2 a = control[(k + n - 1) % n], b = control[k];
            Vector2 c = control[(k + 1) % n], d = control[(k + 2) % n];
            outline[i] = .5f * ((2 * b) + (-a + c) * t
                + (2*a - 5*b + 4*c - d) * t*t + (-a + 3*b - 3*c + d) * t*t*t);
        }
        Color[] flamePixels = new Color[size * size], glowPixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 p = new((x + .5f) / size, (y + .5f) / size);
            bool inside = false;
            float distance = 1;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[j], b = outline[i], edge = b - a;
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)
                    inside = !inside;
                distance = Mathf.Min(distance, Vector2.Distance(p,
                    a + edge * Mathf.Clamp01(Vector2.Dot(p-a, edge) / edge.sqrMagnitude)));
            }
            float core = 1 - SmoothRange(.05f, .26f,
                new Vector2(p.x-.49f, (p.y-.32f)*.85f).magnitude);
            Color color = Color.Lerp(new Color(.08f,.48f,1), new Color(.25f,.95f,1),
                Mathf.Clamp01(distance * 18));
            color = Color.Lerp(color, new Color(.85f,1,1), core);
            float eye = Mathf.Min(new Vector2((p.x-.4f)/.027f,(p.y-.32f)/.047f).magnitude,
                new Vector2((p.x-.6f)/.027f,(p.y-.34f)/.047f).magnitude);
            color = Color.Lerp(new Color(.04f,.18f,.38f), color, SmoothRange(.7f,1.1f,eye));
            color.a = SmoothRange(-.012f,.012f,inside ? distance : -distance);
            flamePixels[y*size+x] = color;
            float radius = Vector2.Distance(p, new Vector2(.5f,.5f)) * 2;
            glowPixels[y*size+x] = new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-radius),2));
        }
        spiritTexture.SetPixels(flamePixels); spiritTexture.Apply(false, true);
        spiritGlow.SetPixels(glowPixels); spiritGlow.Apply(false, true);
    }

    private static float SmoothRange(float from, float to, float value) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

    private void PlayComboSound(int stage)
    {
        if (comboAudio == null || comboClips == null)
            return;

        comboAudio.PlayOneShot(comboClips[stage - 1], 0.25f + stage * 0.08f);
    }

    private static AudioClip[] CreateComboClips()
    {
        AudioClip[] clips = new AudioClip[5];
        for (int stage = 1; stage <= clips.Length; stage++)
            clips[stage - 1] = CreateChime(stage);
        return clips;
    }

    private static AudioClip CreateChime(int stage)
    {
        const int sampleRate = 44100;
        float duration = 0.12f + stage * 0.055f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        float baseFrequency = 420f * Mathf.Pow(1.12246f, stage - 1);

        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)sampleRate;
            float envelope = Mathf.Pow(1f - i / (float)sampleCount, 2f);
            float note = Mathf.Sin(2f * Mathf.PI * baseFrequency * time);
            float sparkle = Mathf.Sin(2f * Mathf.PI * baseFrequency * 2f * time) * 0.25f;
            float chord = stage >= 3
                ? Mathf.Sin(2f * Mathf.PI * baseFrequency * 1.5f * time) * 0.25f
                : 0f;
            samples[i] = (note + sparkle + chord) * envelope * 0.32f;
        }

        AudioClip clip = AudioClip.Create($"Combo Stage {stage}", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (player != null)
            player.ScoreAdded -= ShowPopup;
        if (spiritTexture != null) Destroy(spiritTexture);
        if (spiritGlow != null) Destroy(spiritGlow);
        if (comboClips != null)
            foreach (AudioClip clip in comboClips)
                if (clip != null) Destroy(clip);
    }
}
