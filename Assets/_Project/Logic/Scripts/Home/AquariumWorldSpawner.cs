using System.Collections.Generic;
using UnityEngine;

public class AquariumWorldSpawner : MonoBehaviour
{
    [Header("Spawn Ikan")]
    [SerializeField] private AquariumFishSwimmer fishSwimmerPrefab;
    [SerializeField] private Transform swimAreaParent;
    [SerializeField] private float swimMinLocalX = -1.4f;
    [SerializeField] private float swimMaxLocalX = 1.4f;
    [SerializeField] private float minSpeed = 0.8f;
    [SerializeField] private float maxSpeed = 1.8f;

    private readonly List<GameObject> spawnedFishObjects = new List<GameObject>();

    private void OnEnable()
    {
        if (AquariumStorageManager.Instance != null)
        {
            AquariumStorageManager.Instance.OnAquariumChanged += RebuildSwimmers;
        }
        RebuildSwimmers();
    }

    private void Start()
    {
        if (AquariumStorageManager.Instance != null)
        {
            AquariumStorageManager.Instance.OnAquariumChanged -= RebuildSwimmers;
            AquariumStorageManager.Instance.OnAquariumChanged += RebuildSwimmers;
        }
        RebuildSwimmers();
    }

    private void OnDisable()
    {
        if (AquariumStorageManager.Instance != null)
        {
            AquariumStorageManager.Instance.OnAquariumChanged -= RebuildSwimmers;
        }
    }

    public void RebuildSwimmers()
    {
        for (int i = spawnedFishObjects.Count - 1; i >= 0; i--)
        {
            if (spawnedFishObjects[i] != null)
            {
                Destroy(spawnedFishObjects[i]);
            }
        }
        spawnedFishObjects.Clear();

        if (AquariumStorageManager.Instance == null || fishSwimmerPrefab == null) return;

        Transform parent = swimAreaParent != null ? swimAreaParent : transform;
        var list = AquariumStorageManager.Instance.StoredFish;

        for (int i = 0; i < list.Count; i++)
        {
            StoredFishEntry entry = list[i];
            float startX = Mathf.Lerp(swimMinLocalX, swimMaxLocalX, (i + 1f) / (list.Count + 1f));
            Vector3 localPos = new Vector3(startX, 0f, 0f);

            AquariumFishSwimmer swimmer = Instantiate(fishSwimmerPrefab, parent);
            swimmer.transform.localPosition = localPos;

            float speed = Random.Range(minSpeed, maxSpeed);
            int dir = (i % 2 == 0) ? 1 : -1;
            swimmer.InitializeSwim(entry.swimSprite, swimMinLocalX, swimMaxLocalX, speed, dir);

            spawnedFishObjects.Add(swimmer.gameObject);
        }
    }
}