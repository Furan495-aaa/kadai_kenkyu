using System.Collections;
using System.Reflection;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Landmine : MonoBehaviour
{
    [Header("検知・タイミング設定")]
    [Tooltip("地雷を起動させるタグ（例: Player, Enemy）")]
    [SerializeField] private string[] triggerTags = { "Player", "Enemy" };

    [Tooltip("踏まれてから爆発するまでの時間（秒）")]
    [SerializeField] private float fuseDelay = 0.3f;

    [Tooltip("予兆中の点滅間隔（秒）")]
    [SerializeField] private float blinkInterval = 0.1f;

    [Header("爆発の設定")]
    [Tooltip("爆発の半径")]
    [SerializeField] private float explosionRadius = 2.0f;

    [Tooltip("爆発ダメージ")]
    [SerializeField] private int damage = 10;

    [Tooltip("吹き飛ばす力（ノックバック）")]
    [SerializeField] private float knockbackForce = 10f;

    [Tooltip("ダメージを与える対象のレイヤー（PlayerとEnemyの両方をチェック）")]
    [SerializeField] private LayerMask damageableLayers;

    [Tooltip("エネミー側で呼び出すダメージメソッド名（例: TakeDamage）")]
    [SerializeField] private string enemyDamageMethodName = "TakeDamage";

    [Header("演出（任意）")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color warningColor = Color.red;
    [SerializeField] private GameObject explosionEffectPrefab;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip armSound;
    [SerializeField] private AudioClip explodeSound;

    private bool isTriggered = false;
    private Color originalColor;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        // トリガー判定を確実にする
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isTriggered) return;

        if (HasMatchingTagInHierarchy(other.transform))
        {
            isTriggered = true;
            StartCoroutine(ArmAndExplodeRoutine());
        }
    }

    // コライダーが子オブジェクトにある場合も考慮し、自身または親のタグを確認
    private bool HasMatchingTagInHierarchy(Transform target)
    {
        Transform current = target;
        while (current != null)
        {
            foreach (string tagName in triggerTags)
            {
                if (!string.IsNullOrEmpty(tagName) && current.CompareTag(tagName))
                {
                    return true;
                }
            }
            current = current.parent;
        }
        return false;
    }

    private IEnumerator ArmAndExplodeRoutine()
    {
        if (audioSource != null && armSound != null)
        {
            audioSource.PlayOneShot(armSound);
        }

        float elapsed = 0f;
        bool toggleColor = false;

        // 爆発までのカウントダウン中に点滅させる
        while (elapsed < fuseDelay)
        {
            if (spriteRenderer != null)
            {
                toggleColor = !toggleColor;
                spriteRenderer.color = toggleColor ? warningColor : originalColor;
            }

            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        Explode();
    }

    private void Explode()
    {
        // 爆発エフェクト生成
        if (explosionEffectPrefab != null)
        {
            Instantiate(explosionEffectPrefab, transform.position, Quaternion.identity);
        }

        // 爆発音再生
        if (audioSource != null && explodeSound != null)
        {
            audioSource.PlayOneShot(explodeSound);
        }

        // 範囲内の対象を取得
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius, damageableLayers);

        foreach (Collider2D hit in hits)
        {
            ApplyDamage(hit);

            // ノックバック処理（Rigidbody2Dを持つ対象を爆心地から押し出す）
            Rigidbody2D rb = hit.GetComponentInParent<Rigidbody2D>();
            if (rb != null)
            {
                Vector2 dir = ((Vector2)hit.transform.position - (Vector2)transform.position).normalized;
                // 少し上方向への跳ね上がりを入れると2Dアクションらしくなりやすい
                dir = (dir + Vector2.up * 0.35f).normalized;
                rb.AddForce(dir * knockbackForce, ForceMode2D.Impulse);
            }
        }

        Destroy(gameObject);
    }

    private void ApplyDamage(Collider2D hit)
    {
        // 1. プレイヤー（針と同じ PlayerDamage コンポーネント）
        PlayerDamage playerDamage = hit.GetComponentInParent<PlayerDamage>();
        if (playerDamage != null)
        {
            playerDamage.TakeDamage(damage, transform.position);
            return;
        }

        // 2. エネミー側：指定メソッド名（デフォルト TakeDamage）を探索して呼び出し
        if (string.IsNullOrEmpty(enemyDamageMethodName)) return;

        MonoBehaviour[] behaviours = hit.GetComponentsInParent<MonoBehaviour>();
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour == null) continue;

            System.Type type = behaviour.GetType();

            // TakeDamage(int) を探す
            MethodInfo singleIntMethod = type.GetMethod(
                enemyDamageMethodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new System.Type[] { typeof(int) },
                null
            );
            if (singleIntMethod != null)
            {
                singleIntMethod.Invoke(behaviour, new object[] { damage });
                return;
            }

            // TakeDamage(int, Vector3) を探す
            MethodInfo intAndVec3Method = type.GetMethod(
                enemyDamageMethodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new System.Type[] { typeof(int), typeof(Vector3) },
                null
            );
            if (intAndVec3Method != null)
            {
                intAndVec3Method.Invoke(behaviour, new object[] { damage, transform.position });
                return;
            }

            // TakeDamage(int, Vector2) を探す
            MethodInfo intAndVec2Method = type.GetMethod(
                enemyDamageMethodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new System.Type[] { typeof(int), typeof(Vector2) },
                null
            );
            if (intAndVec2Method != null)
            {
                intAndVec2Method.Invoke(behaviour, new object[] { damage, (Vector2)transform.position });
                return;
            }
        }
    }

    // シーンビューで爆発範囲を視覚化
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.35f);
        Gizmos.DrawSphere(transform.position, explosionRadius);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}