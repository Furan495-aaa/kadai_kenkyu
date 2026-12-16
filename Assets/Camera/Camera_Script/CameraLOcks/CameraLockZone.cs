using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraLockZone : MonoBehaviour
{
    [Header("カメラ＆範囲設定")]
    [SerializeField] private UnityEngine.Camera mainCamera;
    [SerializeField] private BoxCollider2D viewBounds;

    [Header("カメラ固定軸のチェック")]
    [SerializeField] private bool lockX = false;
    [SerializeField] private bool lockY = true;

    [Header("制作中の枠表示")]
    [SerializeField] private Color gizmoColor = Color.green;

    [Header("敵の出現設定")]
    [SerializeField] private bool spawnEnemy = false;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private EnemySpawnTarget spawnTarget;

    [Tooltip("Spawn Pointsが1つだけでも複数体出したい場合の出現数（Spawn Pointsが複数ある場合はそちらを優先）")]
    [Min(1)]
    [SerializeField] private int spawnCount = 1;

    [Tooltip("全員倒したらカメラ固定を解除する")]
    [SerializeField] private bool unlockCameraWhenAllDefeated = true;

    private bool hasTriggered = false;
    private readonly List<GameObject> spawnedEnemies = new List<GameObject>();
    private Coroutine watchCoroutine;

    private void Awake()
    {
        if (viewBounds == null)
        {
            viewBounds = GetComponent<BoxCollider2D>();
        }

        if (mainCamera == null)
        {
            mainCamera = UnityEngine.Camera.main;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasTriggered || !collision.CompareTag("Player")) return;
        hasTriggered = true;

        RequestCameraToLock();

        if (spawnEnemy)
        {
            SpawnEnemies();

            if (unlockCameraWhenAllDefeated && spawnedEnemies.Count > 0)
            {
                if (watchCoroutine != null)
                {
                    StopCoroutine(watchCoroutine);
                }
                watchCoroutine = StartCoroutine(WatchEnemiesUntilCleared());
            }
        }
    }

    private void RequestCameraToLock()
    {
        UnityEngine.Camera cam = mainCamera != null ? mainCamera : UnityEngine.Camera.main;
        BoxCollider2D boundsCol = viewBounds != null ? viewBounds : GetComponent<BoxCollider2D>();
        if (cam == null || boundsCol == null) return;

        Camera customCam = cam.GetComponent<Camera>();
        if (customCam == null) return;

        Bounds b = boundsCol.bounds;

        float halfHeight = cam.orthographic ? cam.orthographicSize : b.extents.y;
        float halfWidth = halfHeight * cam.aspect;

        float minX = b.min.x + halfWidth;
        float maxX = b.max.x - halfWidth;
        float minY = b.min.y + halfHeight;
        float maxY = b.max.y - halfHeight;

        if (minX > maxX) minX = maxX = b.center.x;
        if (minY > maxY) minY = maxY = b.center.y;

        customCam.ApplyZoneRequest(minX, maxX, minY, maxY, b.center.x, b.center.y, lockX, lockY);
    }

    private void SpawnEnemies()
    {
        spawnedEnemies.Clear();

        if (enemyPrefab == null) return;

        List<Vector3> positions = spawnTarget != null
            ? spawnTarget.GetSpawnPositions()
            : new List<Vector3> { transform.position };

        int totalToSpawn = positions.Count > 1 ? positions.Count : Mathf.Max(1, spawnCount);

        for (int i = 0; i < totalToSpawn; i++)
        {
            Vector3 pos = positions[i % positions.Count];
            GameObject enemy = Instantiate(enemyPrefab, pos, Quaternion.identity);
            spawnedEnemies.Add(enemy);
        }
    }

    private IEnumerator WatchEnemiesUntilCleared()
    {
        while (true)
        {
            bool anyAlive = false;

            for (int i = 0; i < spawnedEnemies.Count; i++)
            {
                GameObject enemy = spawnedEnemies[i];
                if (enemy != null && enemy.activeInHierarchy)
                {
                    anyAlive = true;
                    break;
                }
            }

            if (!anyAlive)
            {
                UnityEngine.Camera cam = mainCamera != null ? mainCamera : UnityEngine.Camera.main;
                Camera customCam = cam != null ? cam.GetComponent<Camera>() : null;
                if (customCam != null)
                {
                    customCam.ClearZoneRequest();
                }
                watchCoroutine = null;
                yield break;
            }

            yield return null;
        }
    }

    private void OnDrawGizmos()
    {
        BoxCollider2D boundsCol = viewBounds != null ? viewBounds : GetComponent<BoxCollider2D>();
        if (boundsCol == null) return;

        Gizmos.color = gizmoColor;
        Gizmos.DrawWireCube(boundsCol.bounds.center, boundsCol.bounds.size);
    }
}