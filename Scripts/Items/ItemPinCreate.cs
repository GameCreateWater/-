using UnityEngine;


public class ItemPinCreate : MonoBehaviour
{
    private bool _cameraIn = false;
    public bool reticl = false;

    [Header("表示距離")]
    [SerializeField] private float maxDistance = 40f;
    
    [SerializeField] private string hiddenLayerName = "Item";
    [SerializeField] private string outlineLayerName = "ItemAutline";
    private string outlinePinLayerName = "ItemAutlinePic";

    private void LateUpdate()
    {
        var player=PlayerController.player;
        var grabber=player!=null?player.GetComponent<PlayerItemGrabber>():null;
        bool selected=grabber!=null && grabber.CandidateBody!=null
            && GetComponentInParent<Rigidbody>()==grabber.CandidateBody;
        string layer=CanPin() ? selected ? outlinePinLayerName : outlineLayerName : hiddenLayerName;
        int layerNumber=LayerMask.NameToLayer(layer);
        if(layerNumber>=0 && gameObject.layer!=layerNumber)
        {
            gameObject.layer = layerNumber;
            RecursiveSetLayer(gameObject, layerNumber);
        }
        reticl=selected;
    }

    private bool CanPin()
    {
        if(PlayerController.player == null) return false;
        var players = PlayerController.player.transform;

        Vector3 direction = players.position - transform.position;
        float distance = (players.position - transform.position).magnitude;

        // 遠すぎる
        if (distance > maxDistance)
        {
            return false;

        }

        if(GetComponent<DecoItem>()  != null)
        {
            if(GetComponent<DecoItem>().used)return false;
        }
        return true;
    }

    private void RecursiveSetLayer(GameObject targetObject, int layer)
    {
        // 対象オブジェクトの子オブジェクトをチェックする
        foreach (Transform child in targetObject.transform)
        {
            // 子オブジェクトのレイヤーを切り替える
            GameObject childObject = child.gameObject;
            childObject.layer = layer;

            // 再帰的に全ての子オブジェクトを処理する
            RecursiveSetLayer(childObject, layer);
        }
    }

}
