using UnityEngine;

public class DestroyYourselfWithTag : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(Tags.destroyer))
        {
            if (ObjectPooler.Instance != null && ObjectPooler.Instance.IsPooled(gameObject))
            {
                ObjectPooler.Instance.ReturnToPool(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}