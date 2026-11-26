using UnityEngine;

public class GraveBreakGround : MonoBehaviour
{
    Rigidbody rb;
    [SerializeField] BreakableEnemyContainer container;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
    }
    private void OnCollisionEnter(Collision collision)
    {
        if (!gameObject.activeInHierarchy) return;
        if (rb.linearVelocity.y != 0 && collision.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            container.BreakContainer(collision.GetContact(0).point, null, Vector3.zero);
        }
    }
}
