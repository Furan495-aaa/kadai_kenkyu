using System.Collections;
using UnityEngine;

public class Enemy_Attack_B8 : MonoBehaviour
{
    [Header("攻撃目標")]
    [SerializeField] private Transform target;

    [Header("弾の元本")]
    [SerializeField] private GameObject enemiesBullet;

    [Header("弾速")]
    [SerializeField] private float bulletSpeed = 8f;

    [Header("発射位置補正値")]
    [SerializeField] private float adjustPosX = 1f;
    [SerializeField] private float adjustPosY = 1f;
    [SerializeField] private bool flipAdjustXWithScale = true; // 敵が左向きならX補正も反転

    [Header("発射間隔")]
    [SerializeField] private float intervalTime = 0.5f;

    private bool canAttack = true;

    void Update()
    {
        if (canAttack && target != null && enemiesBullet != null)
        {
            Shoot();
        }
    }

    void Shoot()
    {
        canAttack = false;

        // 敵が左向き（localScale.x < 0）なら発射位置のX補正を反転
        float signX = (flipAdjustXWithScale && transform.localScale.x < 0f) ? -1f : 1f;
        Vector2 shootPos = new Vector2(
            transform.position.x + adjustPosX * signX,
            transform.position.y + adjustPosY
        );

        // 発射位置からプレイヤーへの正確な方向ベクトル（長さ1に正規化）
        Vector2 direction = ((Vector2)target.position - shootPos).normalized;

        // プレイヤーがいる正確な角度（度）を計算
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // 弾を生成して角度を合わせる
        GameObject bullet = Instantiate(enemiesBullet, shootPos, Quaternion.Euler(0f, 0f, angle - 180f));

        // 弾を発射（Rigidbody2Dの重力影響を避けたい場合は弾側のGravity Scaleを0にしてください）
        Rigidbody2D rb = bullet.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = direction * bulletSpeed;
        }

        StartCoroutine(AttackInterval());
    }

    IEnumerator AttackInterval()
    {
        yield return new WaitForSeconds(intervalTime);
        canAttack = true;
    }
}