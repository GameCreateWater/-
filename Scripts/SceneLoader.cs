using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public static SceneLoader instance;
    public string nextSceneName;

    private void Start()
    {
        if(instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public void SceneChange(string sceneName)
    { 
        Time.timeScale = 1f;
        nextSceneName = sceneName;
        SceneManager.LoadScene("LoadingScene");
    }
}
