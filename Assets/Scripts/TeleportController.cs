using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class TeleportController : MonoBehaviour
{
    [Serializable]
    public struct TeleportAnchor
    {
        public string zoneName;
        public Transform target;
    }

    public PlayerLocomotion player;
    public CanvasGroup fadeOverlay;
    public float fadeDuration = 0.25f;
    public TeleportAnchor[] anchors;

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
