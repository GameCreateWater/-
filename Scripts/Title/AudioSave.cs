using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.UI;


public class AudioSave : MonoBehaviour
{
    [SerializeField] Slider bgmSlider;
    [SerializeField] Slider seSlider;
    [SerializeField] Slider cameraSlider;
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private AudioSource sorce;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InstallVolumeRestore()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= RestoreSceneVolumes;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += RestoreSceneVolumes;
    }

    private static void RestoreSceneVolumes(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        // 設定パネルが非表示のシーンでも、ロードされたミキサーへ保存値を適用する。
        foreach (var mixer in Resources.FindObjectsOfTypeAll<AudioMixer>()) ApplySavedVolumes(mixer);
    }

    private static void ApplySavedVolumes(AudioMixer mixer)
    {
        if (mixer == null) return;
        if (PlayerPrefs.HasKey("BGMVolume")) mixer.SetFloat("BGMVolume",PlayerPrefs.GetFloat("BGMVolume"));
        if (PlayerPrefs.HasKey("SEVolume")) mixer.SetFloat("SEVolume",PlayerPrefs.GetFloat("SEVolume"));
    }

    private void OnEnable()
    {
        // 初期表示で変更イベントやSE試聴を発火させず、保存値を復元する。
        audioMixer.GetFloat("BGMVolume",out float bgmVolume);
        audioMixer.GetFloat("SEVolume",out float seVolume);
        bgmSlider.SetValueWithoutNotify(Mathf.Clamp(PlayerPrefs.GetFloat("BGMVolume",bgmVolume),bgmSlider.minValue,bgmSlider.maxValue));
        seSlider.SetValueWithoutNotify(Mathf.Clamp(PlayerPrefs.GetFloat("SEVolume",seVolume),seSlider.minValue,seSlider.maxValue));
        ApplySavedVolumes(audioMixer);
        float speed = PlayerPrefs.GetFloat("cameraSpeed", 1f);
        if (speed < cameraSlider.minValue) speed = cameraSlider.minValue;
        if (speed > cameraSlider.maxValue) speed = cameraSlider.maxValue;
        cameraSlider.SetValueWithoutNotify(speed);
    }
    public void BGMGet()
    {
        audioMixer.SetFloat("BGMVolume", bgmSlider.value);
        PlayerPrefs.SetFloat("BGMVolume", bgmSlider.value);
        PlayerPrefs.Save();
    }

    public void SEGet()
    {
        audioMixer.SetFloat("SEVolume", seSlider.value);
        PlayerPrefs.SetFloat("SEVolume", seSlider.value);
        PlayerPrefs.Save();
        sorce.Stop();
        sorce.Play();
    }

    public void CameraGet()
    {
        PlayerPrefs.SetFloat("cameraSpeed", cameraSlider.value);
        PlayerPrefs.Save();
    }
}
