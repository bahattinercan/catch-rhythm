using UnityEngine;

public class ChangeColorObs : MonoBehaviour
{
    public EColor eColor;
    public EShape eShape;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(Tags.player))
        {
            GameManager.instance.ChangePlayerTheme(eColor, eShape);
            GameManager.instance.PlayCollectParticle();
            SoundFeedback.Instance?.PlayGatePass();
            CameraShake.Instance?.InduceStress(0.35f);
            HapticFeedback.Instance?.TriggerMedium();
            Destroy(transform.parent.gameObject);
        }
    }
}