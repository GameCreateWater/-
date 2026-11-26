using UnityEngine;

public class CameraManager : MonoBehaviour
{
    public static Camera cameraa;
    public static GameObject itemPin;
    [SerializeField] private GameObject _itemPin;
    [SerializeField] private GameObject _itemCanva;
    public static GameObject itemCanva;
    private void Awake()
    {
//        camera = GetComponent<Camera>();
        itemPin = _itemPin;
        itemCanva = _itemCanva;
    }
}
