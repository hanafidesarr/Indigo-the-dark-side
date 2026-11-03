using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ItemsSpawner : MonoBehaviour
{
  
    public int m_maxPillsCount;
    public List<GameObject> m_picturesPrefabs = new List<GameObject>();
    public GameObject m_eyePillsPrefab;
    [HideInInspector]
    public List<ItemSpawnPlace> m_picturesSpawnPoints = new List<ItemSpawnPlace>();
    [HideInInspector]
    public List<ItemSpawnPlace> m_eyePillsSpawnPoints = new List<ItemSpawnPlace>();
    int r_point;
    int r_pictPref;

    private void Awake()
    {
        RefreshSpawnPoints();
    }

    public void RefreshSpawnPoints()
    {
        m_picturesSpawnPoints.Clear();
        m_eyePillsSpawnPoints.Clear();

        ItemSpawnPlace[] spawn = FindObjectsByType<ItemSpawnPlace>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < spawn.Length; i++)
        {
            if (spawn[i] == null) continue;
            if (spawn[i].m_paperSpawnPoint)
            {
                m_picturesSpawnPoints.Add(spawn[i]);
            }
            else if (spawn[i].m_eyePillsSpawnPoint)
            {
                m_eyePillsSpawnPoints.Add(spawn[i]);
            }
        }
    }

    public void SpawnPills()
    {
        if (m_eyePillsPrefab == null) return;
        if (m_eyePillsSpawnPoints == null || m_eyePillsSpawnPoints.Count == 0)
        {
            RefreshSpawnPoints();
        }

        m_eyePillsSpawnPoints.RemoveAll(p => p == null);
        if (m_eyePillsSpawnPoints.Count == 0) return;

        List<ItemSpawnPlace> availablePoints = new List<ItemSpawnPlace>(m_eyePillsSpawnPoints);

        int countToSpawn = Mathf.Min(m_maxPillsCount, availablePoints.Count);
        for (int i = 0; i < countToSpawn; i++)
        {
            if (availablePoints.Count == 0) break;
            int r_idx = Random.Range(0, availablePoints.Count);
            ItemSpawnPlace sp = availablePoints[r_idx];
            if (sp != null)
            {
                GameObject pills = Instantiate(m_eyePillsPrefab);
                pills.transform.position = sp.transform.position;
                pills.transform.rotation = sp.transform.rotation;
                pills.transform.parent = sp.transform;
            }
            availablePoints.RemoveAt(r_idx);
        }
    }

    public void SpawnPictures(int maxPictCount)
    {
        if (maxPictCount <= 0) return;

        if (m_picturesPrefabs == null || m_picturesPrefabs.Count == 0)
        {
            Debug.LogWarning("[ItemsSpawner] m_picturesPrefabs is empty! Skipping paper spawning.");
            return;
        }

        m_picturesPrefabs.RemoveAll(p => p == null);
        if (m_picturesPrefabs.Count == 0)
        {
            Debug.LogWarning("[ItemsSpawner] No valid paper prefabs found!");
            return;
        }

        if (m_picturesSpawnPoints == null || m_picturesSpawnPoints.Count == 0)
        {
            RefreshSpawnPoints();
        }
        m_picturesSpawnPoints.RemoveAll(p => p == null);

        if (m_picturesSpawnPoints.Count == 0)
        {
            Debug.LogWarning("[ItemsSpawner] No ItemSpawnPlace paper spawn points found in scene!");
            return;
        }

        List<ItemSpawnPlace> availablePoints = new List<ItemSpawnPlace>(m_picturesSpawnPoints);
        List<GameObject> availablePrefabs = new List<GameObject>(m_picturesPrefabs);

        for (int i = 0; i < maxPictCount; i++)
        {
            if (availablePrefabs.Count == 0)
            {
                availablePrefabs.AddRange(m_picturesPrefabs);
            }
            int r_pict = Random.Range(0, availablePrefabs.Count);
            GameObject prefabToSpawn = availablePrefabs[r_pict];
            availablePrefabs.RemoveAt(r_pict);

            Vector3 spawnPos;
            Quaternion spawnRot;
            Transform parentTransform = null;

            if (availablePoints.Count > 0)
            {
                int r_pt = Random.Range(0, availablePoints.Count);
                ItemSpawnPlace chosenPoint = availablePoints[r_pt];
                availablePoints.RemoveAt(r_pt);

                if (chosenPoint != null)
                {
                    spawnPos = chosenPoint.transform.position;
                    spawnRot = chosenPoint.transform.rotation;
                    parentTransform = chosenPoint.transform;
                }
                else
                {
                    continue;
                }
            }
            else
            {
                int r_pt = Random.Range(0, m_picturesSpawnPoints.Count);
                ItemSpawnPlace chosenPoint = m_picturesSpawnPoints[r_pt];
                if (chosenPoint != null)
                {
                    Vector2 randCircle = Random.insideUnitCircle * 2f;
                    spawnPos = chosenPoint.transform.position + new Vector3(randCircle.x, 0f, randCircle.y);
                    spawnRot = chosenPoint.transform.rotation;
                    parentTransform = chosenPoint.transform;
                }
                else
                {
                    continue;
                }
            }

            if (prefabToSpawn != null)
            {
                GameObject pict = Instantiate(prefabToSpawn);
                pict.transform.position = spawnPos;
                pict.transform.rotation = spawnRot;
                if (parentTransform != null)
                {
                    pict.transform.parent = parentTransform;
                }
            }
        }
    }
}
