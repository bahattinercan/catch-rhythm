using UnityEngine;

public class ChangeColorObs : MonoBehaviour
{
    public EColor eColor;
    public EShape eShape;

    private void Start()
    {
        MeshFilter preview = GetComponentInChildren<MeshFilter>();
        MeshListSO meshes = Resources.Load<MeshListSO>("Player_" + typeof(MeshListSO).Name);
        if (preview != null && meshes != null && (int)eShape >= 0 && (int)eShape < meshes.list.Count)
            preview.mesh = meshes.list[(int)eShape];
    }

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
