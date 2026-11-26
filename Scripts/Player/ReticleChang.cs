using UnityEngine;

public class ReticleChang : MonoBehaviour
{
    [SerializeField]private PlayerItemGrabber grabber;
    [SerializeField] private GameObject reticle1;
    [SerializeField] private GameObject reticle2;

    private void Update()
    {
        // 新しい操作案内がある本編では、二重の照準と重複した拾い判定を止める。
        if (GameplayGuidance.Instance != null)
        {
            reticle1.SetActive(false);reticle2.SetActive(false);
            return;
        }
        if (grabber.TryGrab())
        {
            reticle2.SetActive(true);
            reticle1.SetActive(false);
        }
        else
        {
            reticle1.SetActive(true);
            reticle2.SetActive(false);
        }
        if (grabber.TryGrab())
        {
            reticle2.SetActive(true);
            reticle1.SetActive(false);
        }
        else
        {
            reticle1.SetActive(true);
            reticle2.SetActive(false);
        }
    }
}
