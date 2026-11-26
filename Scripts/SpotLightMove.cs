using System.Collections;
using System.Drawing;
using UnityEngine;
using Color = UnityEngine.Color;

public class SpotLightMove : MonoBehaviour
{
    [SerializeField] private GameObject stage;
    Bounds bounds;
    bool _move = false;
    Vector3 _nowPos;
    Vector3 _newPos;
    [SerializeField] private float _posHight;
    float _nowTime;
    [SerializeField]private float _moveTime;

    private void Start()
    {
        bounds = stage.GetComponent<BoxCollider>().bounds;
        _nowPos = transform.position;
    }

    private void Update()
    {
        if(stage == null)return;

        if (!_move)
        {
            _nowTime = 0;
            _nowPos = transform.position;
            _newPos = new Vector3(Random.Range(bounds.min.x,bounds.max.x),_posHight, Random.Range(bounds.min.z, bounds.max.z));
            Color newColor = Color.HSVToRGB(Random.Range(0f,1f), 1f, 1f);
            GetComponent<Light>().color = newColor;
            _move = true;
        }
        else
        {
            _nowTime += Time.deltaTime;
            transform.position =@Vector3.Lerp(_nowPos, _newPos, _nowTime/_moveTime);
            if(_nowTime/_moveTime >= 1)
            {
                _move = false;
            }
        }
    }
}
