using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Implements the Inspect verb: finds the artwork in front of the camera, then opens and closes its panel.</summary>
public class InteractionRaycaster : MonoBehaviour
{
    [Tooltip("Camera the ray is cast from. Falls back to the main camera if empty.")]
    public Camera viewCamera;
    [Tooltip("Player frozen while a panel is open.")]
    public PlayerLocomotion locomotion;
    [Tooltip("Source that plays the inspection chime.")]
    public AudioSource audioSource;
    [Tooltip("Maximum distance in meters at which an artwork can be inspected.")]
    public float maxDistance = 4.5f;
    [Tooltip("Total shown by the counter. Replaced at start by the number of artworks found in the scene.")]
    public int totalArtworks = 8;

    public event Action<InteractableArtwork> OnHoverChanged;
    public event Action<InteractableArtwork> OnInspectOpened;
    public event Action OnInspectClosed;
    public event Action<int, int> OnInspectedCountChanged;

    public InteractableArtwork HoveredArtwork => hoveredArtwork;
    public InteractableArtwork ActiveArtwork => activeArtwork;
    public bool IsInspecting => activeArtwork != null;
    public int InspectedCount => inspectedCount;

    // Every layer except layer 2, the built-in "Ignore Raycast" layer.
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

    /// <summary>Updates the highlight and raises OnHoverChanged only when the target changes.</summary>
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

    /// <summary>Opens the panel and freezes the player. Each artwork is counted only the first time.</summary>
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

    /// <summary>Closes the panel and lets the player move again.</summary>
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

    /// <summary>Generates the chime in code (two decaying sine waves), so no audio file is needed.</summary>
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
