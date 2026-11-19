using System.Collections;
using UnityEngine;

/// <summary>
/// Controls audible music playback start delay to achieve millisecond-accurate beat synchronization
/// with the lookahead audio analysis stream in AudioPeer.
/// Lookahead offset = spawnDistance (92.85) / trackSpeed (30.0) = 3.095 seconds.
/// </summary>
public class MusicController : MonoBehaviour
{
    [Tooltip("Delay in seconds before audible playback begins to allow oncoming obstacles to reach player")]
    public float startDelay = 3.095f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        StartCoroutine(StartMusicCo());
    }

    private IEnumerator StartMusicCo()
    {
        if (startDelay > 0.001f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        if (audioSource != null && !audioSource.isPlaying && GameManager.instance != null && GameManager.instance.eGameState == EGameState.play)
        {
            audioSource.Play();
        }
    }
}
