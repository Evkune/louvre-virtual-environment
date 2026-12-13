using UnityEngine;

public class ZoneTrigger : MonoBehaviour
{
    public string zoneName;
    public HUDController hud;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && hud != null)
        {
            hud.SetCurrentZone(zoneName);
        }
    }
}
