using UnityEngine;
using UnityEngine.Audio;

/// <summary>ゲーム中のデコ合計に応じてBGMの音量と曲を変化させます。</summary>
public sealed class DecorationBgmController : MonoBehaviour
{
    [SerializeField] private AudioClip initialClip;
    [SerializeField] private AudioClip decoratedClip;
    [SerializeField] private AudioClip EndgameClip;
    [SerializeField] private AudioMixerGroup bgmMixerGroup;
    [SerializeField]private BackGroundChanger _backChanger;
    [SerializeField]private GameObject _moveSpot;
    [SerializeField] private GameObject _lightSpot;
    [SerializeField, Min(1)] private int changeMusicAt = 5;
    [SerializeField, Range(0f, 1f)] private float initialVolume = 0.08f;
    [SerializeField, Range(0f, 1f)] private float volumePerDecoration = 0.12f;
    [SerializeField, Range(0f, 1f)] private float maximumVolume = 0.8f;

    [Header("BGM変更のスコア値")]
    [SerializeField] private int _midScore;
    [SerializeField] private int _endScore;

    [SerializeField] private PlayerController _player;
    private AudioSource bgmSource;
    private bool musicChanged;
    private GameMode mode =GameMode.Nomal;
    // AI-ASSISTED START: 抽選側が現在の演出段階を読み取れるようにします。
    public enum GameMode { Nomal,MidGame,Endgame }
    public GameMode CurrentMode => mode;
    // AI-ASSISTED END

    private void Awake()
    {
        _lightSpot.SetActive(false);
        _backChanger.enabled = false;
        _moveSpot.SetActive(false);

        // 既存の環境音AudioSourceとは別に、変化するBGM専用Sourceを追加します。
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.outputAudioMixerGroup = bgmMixerGroup;
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        bgmSource.clip = initialClip;
        if (bgmSource.clip != null)
            bgmSource.Play();
    }

    private void Update()
    {
        if(_player == null)return;

        if(_player.Score > _endScore && mode != GameMode.Endgame)
        {
            EndGameProgress();
        }else if(_player.Score > _midScore && mode != GameMode.MidGame)
        {
            MidGameProgress(_player.Score);
        }
    }

    private void MidGameProgress(int scores)
    {
        if (bgmSource == null)
            return;

        bgmSource.volume = Mathf.Min(
            maximumVolume,
            initialVolume + volumePerDecoration);

        if (musicChanged || decoratedClip == null)
            return;

        musicChanged = true;
        bgmSource.Stop();
        bgmSource.clip = decoratedClip;
        bgmSource.Play();
        mode = GameMode.MidGame;
    }

    private void EndGameProgress()
    {
        _moveSpot.SetActive(true);
        _backChanger.enabled = true;
        _lightSpot.SetActive(true);
        musicChanged = true;
        bgmSource.Stop();
        bgmSource.clip = EndgameClip;
        bgmSource.Play();
        mode = GameMode.Endgame;
    }
}
