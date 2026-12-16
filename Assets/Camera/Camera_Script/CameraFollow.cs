using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player;
    private bool isLocked = false;
    private float lockYPosition;

    void LateUpdate()
    {
        if (player == null) return;

        if (!isLocked)
        {
            transform.position = new Vector3(player.position.x, player.position.y, transform.position.z);
        }
        else
        {
            // X軸はプレイヤーに追従し、Y軸だけ固定
            transform.position = new Vector3(player.position.x, lockYPosition, transform.position.z);
        }
    }

    public void Lock(Vector3 pos)
    {
        lockYPosition = pos.y;
        isLocked = true;
    }

    public void Unlock()
    {
        isLocked = false;
    }
}