using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnerWithAudio : MonoBehaviour
{
    private bool canSpawn = true;
    private bool prefabConfigurationChecked;
    private bool hasLoggedSpawnError;
    public GameObject spawnedGO, obsPrefab;
    public Material goodMat, badMat;
    private Transform playerPos;
    private AudioPeer audioPeer;
    private int obsIndex = 2;
    private int prefabType = 1;

    private void Start()
    {
        if (!ValidatePrefabConfiguration())
            return;
        audioPeer = GetComponent<AudioPeer>();
        playerPos = GameObject.FindGameObjectWithTag(Tags.playerMovement).transform;
    }

    private void Update()
    {
        SpawnCube();
    }

    private void SpawnCube()
    {
        if (!ValidatePrefabConfiguration())
            return;

        if (audioPeer.highestBand > .65f && audioPeer.highestBand2 > .45f && canSpawn)
        {
            canSpawn = false;
            Vector3 spawnPosition = new Vector3(0, GameManager.instance.ObsSpawnY, playerPos.position.z + GameManager.instance.spawnDistance);
            if (ObjectPooler.Instance != null)
            {
                if (!ObjectPooler.Instance.TrySpawnFromPool(obsPrefab, spawnPosition, Quaternion.identity, out spawnedGO, transform))
                {
                    DisableSpawningWithError("ObjectPooler could not spawn configured obstacle prefab '" + obsPrefab.name + "'.");
                    return;
                }
            }
            else
            {
                spawnedGO = Instantiate(obsPrefab, spawnPosition, Quaternion.identity);
                spawnedGO.transform.SetParent(transform);
            }
            if (spawnedGO == null)
            {
                DisableSpawningWithError("Obstacle prefab '" + obsPrefab.name + "' produced no spawn instance.");
                return;
            }
            int randomSayi = Random.Range(0, 100);
            if (randomSayi < 80)
            {
                // sağa sola +1
                if (Random.Range(0, 2) == 0 ? true : false)
                {
                    obsIndex--;
                    if (obsIndex < 0)
                        obsIndex = 1;
                }
                else
                {
                    obsIndex++;
                    if (obsIndex > 4)
                        obsIndex = 3;
                }
            }
            for (int i = 0; i < spawnedGO.transform.childCount; i++)
            {
                Transform child = spawnedGO.transform.GetChild(i);
                Obstacle obs = child.GetComponent<Obstacle>();
                MeshRenderer rend = child.childCount > 0 ? child.GetChild(0).GetComponent<MeshRenderer>() : null;

                if (i == obsIndex)
                {
                    child.name = "good";
                    if (obs != null) obs.color = GameManager.instance.spawnColorType;
                    if (rend != null) rend.material = goodMat;
                }
                else
                {
                    child.name = "bad";
                    child.gameObject.SetActive(true);
                    if (child.childCount > 0) child.GetChild(0).gameObject.SetActive(true);
                    if (obs != null) obs.color = GameManager.instance.antiColorType;
                    if (rend != null) rend.material = badMat;
                }
            }

            CreateEmptySpacesInObs(spawnedGO.transform);
            StartCoroutine(SpawnDelayCo());
        }
    }

    private bool ValidatePrefabConfiguration()
    {
        if (prefabConfigurationChecked)
        {
            if (obsPrefab == null)
                DisableSpawningWithError("SpawnerWithAudio is missing required obstacle prefab reference 'obsPrefab'. Spawning is disabled.");
            return obsPrefab != null && canSpawn;
        }

        prefabConfigurationChecked = true;
        if (obsPrefab != null)
            return true;

        DisableSpawningWithError("SpawnerWithAudio is missing required obstacle prefab reference 'obsPrefab'. Spawning is disabled.");
        return false;
    }

    private void DisableSpawningWithError(string message)
    {
        canSpawn = false;
        if (hasLoggedSpawnError)
            return;
        hasLoggedSpawnError = true;
        Debug.LogError(message, this);
    }

    private void CreateEmptySpacesInObs(Transform obs)
    {
        switch (obsIndex)
        {
            case 0:
                obs.GetChild(1).gameObject.SetActive(false);
                break;

            case 1:
                obs.GetChild(2).gameObject.SetActive(false);
                break;

            case 2:
                if (Random.Range(0, 2) == 1)
                {
                    obs.GetChild(1).gameObject.SetActive(false);
                }
                else
                {
                    obs.GetChild(3).gameObject.SetActive(false);
                }
                break;

            case 3:
                obs.GetChild(2).gameObject.SetActive(false);
                break;

            case 4:
                obs.GetChild(3).gameObject.SetActive(false);
                break;

            default:
                Debug.Log("Boyle bir index yok");
                break;
        }
    }

    private IEnumerator SpawnDelayCo()
    {
        yield return new WaitForSeconds(GameManager.instance.spawnDelay);
        canSpawn = true;
    }
}
