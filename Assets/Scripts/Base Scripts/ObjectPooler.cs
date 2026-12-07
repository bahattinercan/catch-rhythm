using System.Collections.Generic;
using UnityEngine;

public class ObjectPooler : MonoBehaviour
{
    public static ObjectPooler Instance { get; private set; }

    private readonly Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();
    private readonly Dictionary<GameObject, string> instancePrefabKeys = new Dictionary<GameObject, string>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public bool TrySpawnFromPool(GameObject prefab, Vector3 position, Quaternion rotation, out GameObject instance, Transform parent = null)
    {
        instance = null;
        if (prefab == null) return false;
        string key = prefab.name;

        if (!poolDictionary.ContainsKey(key))
        {
            poolDictionary[key] = new Queue<GameObject>();
        }

        Queue<GameObject> queue = poolDictionary[key];
        instance = null;

        while (queue.Count > 0)
        {
            GameObject candidate = queue.Dequeue();
            if (candidate != null)
            {
                instance = candidate;
                break;
            }
        }

        if (instance == null)
        {
            instance = Instantiate(prefab, position, rotation, parent);
            instancePrefabKeys[instance] = key;
        }
        else
        {
            instance.transform.SetParent(parent);
            instance.transform.position = position;
            instance.transform.rotation = rotation;
            ResetChildren(instance.transform);
            instance.SetActive(true);
        }

        return instance != null;
    }

    public bool IsPooled(GameObject obj)
    {
        return obj != null && instancePrefabKeys.ContainsKey(obj);
    }

    public void ReturnToPool(GameObject instance)
    {
        if (instance == null) return;

        if (instancePrefabKeys.TryGetValue(instance, out string key))
        {
            instance.SetActive(false);
            ResetChildren(instance.transform);
            poolDictionary[key].Enqueue(instance);
        }
        else
        {
            Destroy(instance);
        }
    }

    private void ResetChildren(Transform parent)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            child.gameObject.SetActive(true);
            if (child.childCount > 0)
            {
                for (int j = 0; j < child.childCount; j++)
                {
                    child.GetChild(j).gameObject.SetActive(true);
                }
            }
        }
    }
}
