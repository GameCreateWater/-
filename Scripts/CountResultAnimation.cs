using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CountResultAnimation : MonoBehaviour
{
    private ActionCountResultUI actionResult;
    [Header("合成アニメーションの終着位置")]
    [SerializeField] Transform _endPoint;
    [Header("1つにつき移動時間")]
    [SerializeField] private float _moveTime;

    [Header("生成アイテム")]
    [SerializeField] private GameObject prefab;
    [Header("それぞれのImage")]
    [SerializeField] private GameObject _killImage;
    [SerializeField] private GameObject _decoImage;
    [SerializeField] private GameObject _breakImage;

    [Header("それぞれのImage")]
    [SerializeField] private Sprite _killSprite;
    [SerializeField] private Sprite _decoSprite;
    [SerializeField] private Sprite _breakSprite;

    List<GameObject> _objList = new List<GameObject>();
    List<float> _objMoveTimer = new List<float>();
    private void Start()
    {
         actionResult = new ActionCountResultUI();
    }

    private void FixedUpdate()
    {
        //生成したオブジェクトの移動
        if (_objList.Count > 0)
        {
            for (int i = 0; i < _objList.Count - 1; i++)
            {
                _objList[i].transform.position = Vector3.Lerp(_objList[i].transform.position, _endPoint.position, _objMoveTimer[i] / _moveTime);
                _objMoveTimer[i] += Time.deltaTime;
                if (_objMoveTimer[i] > _moveTime)
                {
                    var destroyObj = _objList[i];
                    _objList.RemoveAt(i);
                    _objMoveTimer.RemoveAt(i);
                    Destroy(destroyObj);
                    i--;
                }
            }
        }
    }
    public void StartAnimation()
    {
        Debug.Log("アニメーションスタート");
        StartCoroutine(AnimationItemRun(_killSprite,_killImage.transform,ActionCount.Instance.killEnemy));
        StartCoroutine(AnimationItemRun(_decoSprite, _decoImage.transform,ActionCount.Instance.decoCount));
        StartCoroutine(AnimationItemRun(_breakSprite,_breakImage.transform,ActionCount.Instance.breakCount));
    }

    //生成とアニメーション
    private IEnumerator AnimationItemRun(Sprite images,Transform startPos,int count)
    {
        int nowCount = 0;
        while (nowCount < count)
        {
            var obj = Instantiate(prefab,startPos);
            obj.GetComponent<Image>().sprite = images;
            _objList.Add(obj);
            _objMoveTimer.Add(0f);

            nowCount++;
            yield return new WaitForSeconds(_moveTime);
        }
    }
}
