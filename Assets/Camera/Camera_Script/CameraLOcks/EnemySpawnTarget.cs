using System.Collections.Generic;
using UnityEngine;

public class EnemySpawnTarget : MonoBehaviour
{
    [Tooltip("敵を出現させる位置（複数指定可能。空ならこのオブジェクトの位置を使用）")]
    [SerializeField] private List<Transform> spawnPoints = new List<Transform>();

    public List<Vector3> GetSpawnPositions()
    {
        List<Vector3> positions = new List<Vector3>();

        if (spawnPoints != null && spawnPoints.Count > 0)
        {
            for (int i = 0; i < spawnPoints.Count; i++)
            {
                if (spawnPoints[i] != null)
                {
                    positions.Add(spawnPoints[i].position);
                }
            }
        }

        if (positions.Count == 0)
        {
            positions.Add(transform.position);
        }

        return positions;
    }
}