using UnityEngine;

[RequireComponent(typeof(Light))]
public class LightOnAudio : MonoBehaviour
{
    public int band;
    public float minIntensity = 0.5f;
    public float maxIntensity = 3.0f;
    public float smoothSpeed = 15.0f;
    public AudioPeer audioPeer;
    private Light targetLight;

    private void Start()
    {
        targetLight = GetComponent<Light>();
        if (audioPeer == null)
        {
            audioPeer = FindFirstObjectByType<AudioPeer>();
        }
    }

    private void Update()
    {
        if (audioPeer == null || band < 0 || band >= audioPeer.audioBandBuffer.Length)
            return;

        float bandValue = audioPeer.audioBandBuffer[band];
        if (float.IsNaN(bandValue))
        {
            bandValue = 0f;
        }

        float targetIntensity = (bandValue * (maxIntensity - minIntensity)) + minIntensity;
        targetLight.intensity = Mathf.Lerp(targetLight.intensity, targetIntensity, Time.deltaTime * smoothSpeed);
    }
}
