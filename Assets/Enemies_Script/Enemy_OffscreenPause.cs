using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class EnemyOffscreenPause : MonoBehaviour
{
    [Header("停止させる対象（初回登場前のみ有効）")]
    [SerializeField] private bool stopRigidbody2D = true;       // 物理演算・移動を止めるか
    [SerializeField] private bool stopAnimator = true;          // アニメーションを止めるか
    [SerializeField] private bool disableOtherScripts = true;   // 他の制御スクリプトを止めるか

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sr;
    private List<Behaviour> targetBehaviours = new List<Behaviour>();

    private Vector2 savedVelocity;
    private float savedAngularVelocity;
    private bool isPaused = false;
    private bool hasAppearedOnce = false; // 一度でも画面に映ったか

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();

        if (disableOtherScripts)
        {
            MonoBehaviour[] scripts = GetComponents<MonoBehaviour>();
            foreach (var script in scripts)
            {
                if (script != null && script != this)
                {
                    targetBehaviours.Add(script);
                }
            }
        }
    }

    void Start()
    {
        if (sr != null && sr.isVisible)
        {
            // 開始時にすでに画面内にある場合は、初回登場済みとして動かす
            hasAppearedOnce = true;
            SetPaused(false);
        }
        else
        {
            // まだ一度も画面に映っていないので待機（停止）
            SetPaused(true);
        }
    }

    // カメラの視界に入ったとき
    void OnBecameVisible()
    {
        hasAppearedOnce = true;
        SetPaused(false);
    }

    // カメラの視界から出たとき
    void OnBecameInvisible()
    {
        // 一度でも画面に映っていたら、画面外に出ても止めずにそのまま動かす
        if (hasAppearedOnce) return;

        SetPaused(true);
    }

    private void SetPaused(bool pause)
    {
        if (isPaused == pause) return;
        isPaused = pause;

        if (disableOtherScripts)
        {
            foreach (var behaviour in targetBehaviours)
            {
                if (behaviour != null)
                {
                    behaviour.enabled = !pause;
                }
            }
        }

        if (stopAnimator && anim != null)
        {
            anim.enabled = !pause;
        }

        if (stopRigidbody2D && rb != null)
        {
            if (pause)
            {
                savedVelocity = rb.linearVelocity;
                savedAngularVelocity = rb.angularVelocity;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.simulated = false;
            }
            else
            {
                rb.simulated = true;
                rb.linearVelocity = savedVelocity;
                rb.angularVelocity = savedAngularVelocity;
            }
        }
    }
}