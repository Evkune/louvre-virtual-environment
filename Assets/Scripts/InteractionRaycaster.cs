using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class InteractionRaycaster : MonoBehaviour
{
    public Camera viewCamera;
    public PlayerLocomotion locomotion;
    public AudioSource audioSource;
    public float maxDistance = 4.5f;
    public int totalArtworks = 8;

    public event Action<InteractableArtwork> OnHoverChanged;
    public event Action<InteractableArtwork> OnInspectOpened;
    public event Action OnInspectClosed;
    public event Action<int, int> OnInspectedCountChanged;

    public InteractableArtwork HoveredArtwork => hoveredArtwork;
    public InteractableArtwork ActiveArtwork => activeArtwork;
    public bool IsInspecting => activeArtwork != null;
    public int InspectedCount => inspectedCount;

    private const int IgnoreRaycastMask = ~(1 << 2);

    private InteractableArtwork hoveredArtwork;
    private InteractableArtwork activeArtwork;
    private AudioClip inspectChime;
    private int inspectedCount;

    void Awake()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        if (locomotion == null) locomotion = GetComponent<PlayerLocomotion>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    void Start()
    {
        inspectChime = CreateSoftChimeClip();
        int found = FindObjectsByType<InteractableArtwork>(FindObjectsSortMode.None).Length;
        if (found > 0)
        {
            totalArtworks = found;
        }
        OnInspectedCountChanged?.Invoke(inspectedCount, totalArtworks);
    }

    void Update()
    {
        if (IsInspecting)
        {
            bool toggleClose = Keyboard.current != null &&
                (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame);
            if (toggleClose)
            {
                CloseInspection();
            }
            return;
        }

        UpdateHoverTarget();

        if (hoveredArtwork == null)
        {
            return;
        }

        bool pressedE = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        bool clickedWhileLocked = locomotion != null && locomotion.IsCursorLocked &&
            Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (pressedE || clickedWhileLocked)
        {
            OpenInspection(hoveredArtwork);
        }
    }

    private void UpdateHoverTarget()
    {
        InteractableArtwork hitArtwork = null;

        if (viewCamera != null)
        {
            Ray ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, IgnoreRaycastMask, QueryTriggerInteraction.Ignore))
            {
                hitArtwork = hit.collider.GetComponentInParent<InteractableArtwork>();
            }
        }

        if (hitArtwork == hoveredArtwork)
        {
            return;
        }

        if (hoveredArtwork != null)
        {
            hoveredArtwork.SetHighlighted(false);
        }

        hoveredArtwork = hitArtwork;

        if (hoveredArtwork != null)
        {
            hoveredArtwork.SetHighlighted(true);
        }

        OnHoverChanged?.Invoke(hoveredArtwork);
    }

    public void OpenInspection(InteractableArtwork artwork)
    {
        if (artwork == null) return;

        activeArtwork = artwork;
        if (hoveredArtwork != null)
        {
            hoveredArtwork.SetHighlighted(false);
            hoveredArtwork = null;
            OnHoverChanged?.Invoke(null);
        }

        if (artwork.MarkInspected())
        {
            inspectedCount++;
            OnInspectedCountChanged?.Invoke(inspectedCount, totalArtworks);
        }

        if (audioSource != null && inspectChime != null)
        {
            audioSource.PlayOneShot(inspectChime, 0.35f);
        }

        if (locomotion != null)
        {
            locomotion.SetMovementLocked(true);
        }

        OnInspectOpened?.Invoke(artwork);
    }

    public void CloseInspection()
    {
        if (activeArtwork == null) return;

        activeArtwork = null;
        if (locomotion != null)
        {
            locomotion.SetMovementLocked(false);
        }

        OnInspectClosed?.Invoke();
    }

    private static AudioClip CreateSoftChimeClip()
    {
        int sampleRate = 22050;
        int length = Mathf.RoundToInt(sampleRate * 0.22f);
        float[] samples = new float[length];

        for (int i = 0; i < length; i++)
        {
            float t = i / (float)sampleRate;
            float env = Mathf.Exp(-t * 16f);
            float wave = 0.65f * Mathf.Sin(2f * Mathf.PI * 880f * t)
                       + 0.35f * Mathf.Sin(2f * Mathf.PI * 1318.5f * t);
            samples[i] = wave * env * 0.45f;
        }

        var clip = AudioClip.Create("InspectChime", length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
