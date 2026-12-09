using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class Enemy_Flight : MonoBehaviour
{
    [Header("移動速度")]
    [SerializeField] private float moveSpeed = 8.0f;
    [SerializeField] private float upSpeed = 6.0f;
    [SerializeField] private float downSpeed = 6.0f;

    private Rigidbody2D rb;

    [Header("一定距離の維持設定")]
    [SerializeField] private float keepDistance = 4.0f;      // プレイヤーと保ちたい水平距離
    [SerializeField] private float distanceTolerance = 0.6f; // 距離の遊び（この幅以内なら水平移動を抑える）
    [SerializeField] private float YHDist = 2.0f;            // プレイヤー基準の上限オフセット
    [SerializeField] private float YLDist = -2.0f;           // プレイヤー基準の下限オフセット

    [Header("検知の設定")]
    [SerializeField] private LayerMask groundLayer;          // 壁と判定するレイヤー
    [SerializeField] private float wallCheckDistance = 0.4f;   // 前方の壁の検知距離

    [Header("索敵の設定")]
    [SerializeField] private float searchRadius = 6.0f;     // プレイヤーを見つける円の半径
    [SerializeField] private string targetTag = "Player";     // 検索する対象のタグ名
    [SerializeField] private float turnThreshold = 0.15f;     // 真上・真下でのバタつき防止しきい値

    private Transform detectedPlayer;
    private bool isChasing = false;
    private bool isFacingRight = true;
    private Collider2D enemyCollider;
    private bool isVisibleOnScreen = false;

    private float desiredVx = 0f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        enemyCollider = GetComponent<Collider2D>();
        isFacingRight = transform.localScale.x >= 0;
    }

    // ─── 画面外自動停止 ───
    void OnBecameVisible()
    {
        isVisibleOnScreen = true;
    }

    void OnBecameInvisible()
    {
        isVisibleOnScreen = false;
        desiredVx = 0f;
        if (rb != null)
        {
            rb.linearVelocityX = 0f;
            rb.linearVelocityY = 0f;
        }
    }

    void Update()
    {
        if (!isVisibleOnScreen || enemyCollider == null) return;

        Vector2 center = enemyCollider.bounds.center;

        // 1. プレイヤーの索敵（範囲内なら追跡、範囲外なら巡回へ）
        detectedPlayer = null;
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(center, searchRadius);
        foreach (var col in hitColliders)
        {
            if (col.CompareTag(targetTag))
            {
                detectedPlayer = col.transform;
                break;
            }
        }
        isChasing = (detectedPlayer != null);

        // 2. 前方の壁チェック
        float halfWidth = enemyCollider.bounds.extents.x;
        Vector2 wallCheckPos = new Vector2(center.x + (halfWidth + 0.1f) * (isFacingRight ? 1 : -1), center.y);
        bool isWallAhead = Physics2D.Raycast(wallCheckPos, isFacingRight ? Vector2.right : Vector2.left, wallCheckDistance, groundLayer);

        // 3. 【最優先】壁がある場合は反転して巡回方向へ
        if (isWallAhead)
        {
            Flip();
            desiredVx = isFacingRight ? moveSpeed : -moveSpeed;
            rb.linearVelocityY = 0f;
            return;
        }

        // 4. 追跡中：プレイヤーと一定距離（keepDistance）を保つ
        if (isChasing && detectedPlayer != null)
        {
            float dx = detectedPlayer.position.x - transform.position.x;
            float absDx = Mathf.Abs(dx);

            // プレイヤーの方を向く（真上・真下付近のバタつき防止）
            if (dx > turnThreshold && !isFacingRight)
            {
                Flip();
            }
            else if (dx < -turnThreshold && isFacingRight)
            {
                Flip();
            }

            // 目標距離との差分で接近・後退・停止を切り替え
            float minDist = Mathf.Max(0f, keepDistance - distanceTolerance);
            float maxDist = keepDistance + distanceTolerance;

            if (absDx > maxDist)
            {
                // 遠すぎる → プレイヤーへ近づく
                float dirX = Mathf.Sign(dx);
                desiredVx = dirX * moveSpeed;
            }
            else if (absDx < minDist)
            {
                // 近すぎる → プレイヤーから離れる（向きは維持したまま後退）
                float dirX = -Mathf.Sign(dx);
                desiredVx = dirX * (moveSpeed * 0.75f);
            }
            else
            {
                // 適正距離内 → 水平移動を止めて間合いを維持
                desiredVx = 0f;
            }

            // 高度（Y軸）の調整
            float targetYHigh = detectedPlayer.position.y + YHDist;
            float targetYLow = detectedPlayer.position.y + YLDist;

            if (transform.position.y < targetYLow)
            {
                rb.linearVelocityY = upSpeed;
            }
            else if (transform.position.y > targetYHigh)
            {
                rb.linearVelocityY = -downSpeed;
            }
            else
            {
                rb.linearVelocityY = 0f;
            }
        }
        else
        {
            // 未検知時：現在の向きでそのまま浮遊巡回
            desiredVx = isFacingRight ? moveSpeed : -moveSpeed;
            rb.linearVelocityY = 0f;
        }
    }

    void FixedUpdate()
    {
        if (!isVisibleOnScreen) return;
        rb.linearVelocityX = desiredVx;
    }

    private void Flip()
    {
        isFacingRight = !isFacingRight;
        Vector3 localScale = transform.localScale;
        localScale.x *= -1;
        transform.localScale = localScale;
    }

    private void OnDrawGizmosSelected()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;

        Vector2 center = col.bounds.center;

        // 索敵範囲（赤）
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(center, searchRadius);

        // 保ちたい距離の目安（シアン）
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, keepDistance);
    }
}