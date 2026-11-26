using UnityEngine;

public class BackGroundChanger : MonoBehaviour
{
    Camera cam;
    float color;
    [SerializeField]private Material material;
    [SerializeField] private Light _light;

    void Start()
    {
        cam = GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        RenderSettings.skybox = material;
    }

    void Update()
    {
        color += Time.deltaTime;

        if (color > 1)
        {
            color = 0;
        }
        Color newColor = Color.HSVToRGB(color, 1f, 1f);
        material.SetColor("_Tint", newColor); 
        _light.color = newColor;

    }
}
