using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Teleports the player to fixed points of interest (keys 1 to 4) behind a short fade.</summary>
public class TeleportController : MonoBehaviour
{
    [Serializable]
    public struct TeleportAnchor
    {
        [Tooltip("Zone name shown on the HUD after arriving.")]
        public string zoneName;
        [Tooltip("Where the player lands. Only the position is used, the heading is kept.")]
        public Transform target;
    }

    [Tooltip("Player moved by the teleportation.")]
    public PlayerLocomotion player;
    [Tooltip("Full-screen overlay used for the fade. Without it, the teleport is not masked.")]
    public CanvasGroup fadeOverlay;
    [Tooltip("Total fade time in seconds, split equally between fade-out and fade-in (at least 0.05 s each).")]
    public float fadeDuration = 0.25f;
    [Tooltip("Destinations in key order: element 0 is key 1, element 3 is key 4.")]
    public TeleportAnchor[] anchors;

    /// <summary>Raised with the zone name while the screen is covered.</summary>
    public event Action<string> OnTeleported;

    private bool isTeleporting;

    void Update()
    {
        if (isTeleporting || Keyboard.current == null || anchors == null || player == null)
        {
            return;
        }

        if (player.IsMovementLocked)
        {
            return;
        }

        if (Keyboard.current.digit1Key.wasPressedThisFrame) TryTeleport(0);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame) TryTeleport(1);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame) TryTeleport(2);
        else if (Keyboard.current.digit4Key.wasPressedThisFrame) TryTeleport(3);
    }

    /// <summary>Starts a teleport, or does nothing if one is running or the anchor is invalid.</summary>
    public void TryTeleport(int index)
    {
        if (isTeleporting || anchors == null || index < 0 || index >= anchors.Length)
        {
            return;
        }

        if (anchors[index].target == null)
        {
            return;
        }

        StartCoroutine(FadeTeleportRoutine(anchors[index]));
    }

    private IEnumerator FadeTeleportRoutine(TeleportAnchor anchor)
    {
        isTeleporting = true;
        float half = Mathf.Max(0.05f, fadeDuration * 0.5f);

        yield return FadeTo(1f, half);

        player.TeleportTo(anchor.target.position);
        OnTeleported?.Invoke(anchor.zoneName);

        yield return FadeTo(0f, half);
        isTeleporting = false;
    }

    /// <summary>Uses unscaled time, so the fade does not depend on Time.timeScale.</summary>
    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        if (fadeOverlay == null)
        {
            yield break;
        }

        float startAlpha = fadeOverlay.alpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeOverlay.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            yield return null;
        }
        fadeOverlay.alpha = targetAlpha;
    }
}
