using System.Collections.Generic;
using UnityEngine;

public class Camera : MonoBehaviour
{
    [Header("追従対象")]
    [SerializeField] private Transform target;

    [Header("追従限界（通常時）")]
    [SerializeField] private float xmin;
    [SerializeField] private float xmax;
    [SerializeField] private float ymin;
    [SerializeField] private float ymax;

    [Header("軸固定チェック（X / Y / 両方）")]
    [SerializeField] private bool lockX = false;
    [SerializeField] private bool lockY = false;

    [Header("画面内から出さない対象（タグ）")]
    [SerializeField] private bool restrictActorsToCamera = true;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string enemyTag = "Enemy";
    [SerializeField] private float edgePadding = 0.3f;

    [Header("固定中の画面外エネミー停止")]
    [SerializeField] private bool freezeOffscreenEnemiesWhenLocked = true;

    private bool useZoneBounds = false;
    private float zoneMinX;
    private float zoneMaxX;
    private float zoneMinY;
    private float zoneMaxY;

    private bool hasZoneLockPos = false;
    private float zoneLockX;
    private float zoneLockY;

    private UnityEngine.Camera unityCamera;

    private class DisabledEnemyState
    {
        public List<Behaviour> disabledBehaviours = new List<Behaviour>();
        public bool hadRigidbody2D = false;
        public bool previousSimulated = true;
    }

    private readonly Dictionary<GameObject, DisabledEnemyState> frozenEnemies = new Dictionary<GameObject, DisabledEnemyState>();

    private bool IsCameraLocked => lockX || lockY;

    private void Awake()
    {
        unityCamera = GetComponent<UnityEngine.Camera>();
        if (unityCamera == null)
        {
            unityCamera = UnityEngine.Camera.main;
        }
    }

    private void LateUpdate()
    {
        UpdateCameraPosition();

        if (restrictActorsToCamera)
        {
            ClampActorsInsideCamera();
        }

        if (freezeOffscreenEnemiesWhenLocked)
        {
            UpdateOffscreenEnemiesFreezeState();
        }
        else if (frozenEnemies.Count > 0)
        {
            RestoreAllFrozenEnemies();
        }
    }

    private void OnDisable()
    {
        RestoreAllFrozenEnemies();
    }

    private void UpdateCameraPosition()
    {
        float x = transform.position.x;
        float y = transform.position.y;

        float minX = useZoneBounds ? zoneMinX : xmin;
        float maxX = useZoneBounds ? zoneMaxX : xmax;
        float minY = useZoneBounds ? zoneMinY : ymin;
        float maxY = useZoneBounds ? zoneMaxY : ymax;

        if (target != null)
        {
            x = Mathf.Clamp(target.position.x, minX, maxX);
            y = Mathf.Clamp(target.position.y, minY, maxY);
        }

        if (lockX)
        {
            float fixedX = hasZoneLockPos ? zoneLockX : x;
            x = useZoneBounds ? Mathf.Clamp(fixedX, minX, maxX) : fixedX;
        }

        if (lockY)
        {
            float fixedY = hasZoneLockPos ? zoneLockY : y;
            y = useZoneBounds ? Mathf.Clamp(fixedY, minY, maxY) : fixedY;
        }

        transform.position = new Vector3(x, y, transform.position.z);
    }

    private void ClampActorsInsideCamera()
    {
        if (unityCamera == null || !unityCamera.orthographic) return;

        GetCameraBounds(out float minX, out float maxX, out float minY, out float maxY);

        ClampByTag(playerTag, minX, maxX, minY, maxY, onlyIfAlreadyInside: false);
        ClampByTag(enemyTag, minX, maxX, minY, maxY, onlyIfAlreadyInside: true);
    }

    private void ClampByTag(string tagName, float minX, float maxX, float minY, float maxY, bool onlyIfAlreadyInside)
    {
        if (string.IsNullOrEmpty(tagName)) return;

        GameObject[] objects = GameObject.FindGameObjectsWithTag(tagName);
        for (int i = 0; i < objects.Length; i++)
        {
            GameObject obj = objects[i];
            if (obj == null) continue;

            Vector3 pos = obj.transform.position;

            if (onlyIfAlreadyInside)
            {
                bool isInsideX = pos.x >= minX && pos.x <= maxX;
                bool isInsideY = pos.y >= minY && pos.y <= maxY;
                if (!isInsideX || !isInsideY)
                {
                    continue;
                }
            }

            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            pos.y = Mathf.Clamp(pos.y, minY, maxY);
            obj.transform.position = pos;
        }
    }

    private void UpdateOffscreenEnemiesFreezeState()
    {
        if (!IsCameraLocked || unityCamera == null || !unityCamera.orthographic || string.IsNullOrEmpty(enemyTag))
        {
            if (frozenEnemies.Count > 0)
            {
                RestoreAllFrozenEnemies();
            }
            return;
        }

        GetCameraBounds(out float minX, out float maxX, out float minY, out float maxY);

        GameObject[] enemies = GameObject.FindGameObjectsWithTag(enemyTag);
        HashSet<GameObject> currentEnemies = new HashSet<GameObject>();

        for (int i = 0; i < enemies.Length; i++)
        {
            GameObject enemy = enemies[i];
            if (enemy == null) continue;

            currentEnemies.Add(enemy);

            Vector3 pos = enemy.transform.position;
            bool isInsideView = pos.x >= minX && pos.x <= maxX && pos.y >= minY && pos.y <= maxY;

            if (!isInsideView)
            {
                FreezeEnemy(enemy);
            }
            else
            {
                UnfreezeEnemy(enemy);
            }
        }

        // 破棄された敵の記録を掃除
        List<GameObject> toRemove = new List<GameObject>();
        foreach (KeyValuePair<GameObject, DisabledEnemyState> pair in frozenEnemies)
        {
            if (pair.Key == null || !currentEnemies.Contains(pair.Key))
            {
                toRemove.Add(pair.Key);
            }
        }

        for (int i = 0; i < toRemove.Count; i++)
        {
            frozenEnemies.Remove(toRemove[i]);
        }
    }

    private void FreezeEnemy(GameObject enemy)
    {
        if (frozenEnemies.ContainsKey(enemy)) return;

        DisabledEnemyState state = new DisabledEnemyState();

        Behaviour[] behaviours = enemy.GetComponents<Behaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            Behaviour b = behaviours[i];
            if (b == null || b == this || !b.enabled) continue;
            b.enabled = false;
            state.disabledBehaviours.Add(b);
        }

        Rigidbody2D rb = enemy.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            state.hadRigidbody2D = true;
            state.previousSimulated = rb.simulated;
            rb.simulated = false;
        }

        frozenEnemies[enemy] = state;
    }

    private void UnfreezeEnemy(GameObject enemy)
    {
        if (!frozenEnemies.TryGetValue(enemy, out DisabledEnemyState state)) return;

        if (enemy != null)
        {
            for (int i = 0; i < state.disabledBehaviours.Count; i++)
            {
                Behaviour b = state.disabledBehaviours[i];
                if (b != null)
                {
                    b.enabled = true;
                }
            }

            if (state.hadRigidbody2D)
            {
                Rigidbody2D rb = enemy.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.simulated = state.previousSimulated;
                }
            }
        }

        frozenEnemies.Remove(enemy);
    }

    private void RestoreAllFrozenEnemies()
    {
        if (frozenEnemies.Count == 0) return;

        List<GameObject> keys = new List<GameObject>(frozenEnemies.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            UnfreezeEnemy(keys[i]);
        }
    }

    private void GetCameraBounds(out float minX, out float maxX, out float minY, out float maxY)
    {
        float halfHeight = unityCamera.orthographicSize;
        float halfWidth = halfHeight * unityCamera.aspect;

        Vector3 camPos = transform.position;
        minX = camPos.x - halfWidth + edgePadding;
        maxX = camPos.x + halfWidth - edgePadding;
        minY = camPos.y - halfHeight + edgePadding;
        maxY = camPos.y + halfHeight - edgePadding;
    }

    public void ApplyZoneRequest(float minX, float maxX, float minY, float maxY, float centerX, float centerY, bool fixX, bool fixY)
    {
        zoneMinX = minX;
        zoneMaxX = maxX;
        zoneMinY = minY;
        zoneMaxY = maxY;
        useZoneBounds = true;

        zoneLockX = centerX;
        zoneLockY = centerY;
        lockX = fixX;
        lockY = fixY;
        hasZoneLockPos = (fixX || fixY);
    }

    public void ClearZoneRequest()
    {
        useZoneBounds = false;
        hasZoneLockPos = false;
        lockX = false;
        lockY = false;
        RestoreAllFrozenEnemies();
    }
}