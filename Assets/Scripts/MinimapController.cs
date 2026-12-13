using UnityEngine;

public class MinimapController : MonoBehaviour
{
    public Transform player;
    public RectTransform mapRect;
    public RectTransform playerIcon;
    public float worldWidth = 76f;
    public float worldDepth = 36f;

    void LateUpdate()
    {
        if (player == null || mapRect == null || playerIcon == null)
        {
            return;
        }

        Vector3 pos = player.position;
        float u = Mathf.Clamp01(pos.x / worldWidth);
        float v = Mathf.Clamp01(pos.z / worldDepth);

        Vector2 size = mapRect.rect.size;
        playerIcon.anchoredPosition = new Vector2(u * size.x, v * size.y);

        float yaw = player.eulerAngles.y;
        playerIcon.localEulerAngles = new Vector3(0f, 0f, -yaw);
    }
}
