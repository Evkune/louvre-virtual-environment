using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Updates the HUD from interaction and teleport events: where am I, and what can I do.</summary>
public class HUDController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Used to know whether the cursor is locked.")]
    public PlayerLocomotion locomotion;
    [Tooltip("Source of the hover, inspection and counter events.")]
    public InteractionRaycaster raycaster;
    [Tooltip("Source of the zone name after a teleport.")]
    public TeleportController teleportController;

    [Header("Where Am I")]
    [Tooltip("Name of the current zone (top left).")]
    public TMP_Text zoneLabel;

    [Header("What Can I Do")]
    [Tooltip("Reticle, enlarged when an artwork is targeted.")]
    public RectTransform crosshairRect;
    [Tooltip("Reticle image, turned gold when an artwork is targeted.")]
    public Image crosshairImage;
    [Tooltip("Panel shown under the reticle when an artwork can be inspected.")]
    public GameObject promptPanel;
    [Tooltip("Text of the prompt: key, verb and artwork title.")]
    public TMP_Text promptLabel;
    [Tooltip("Number of artworks inspected so far.")]
    public TMP_Text counterLabel;
    [Tooltip("Controls bar, toggled with H.")]
    public GameObject controlsPanel;
    [Tooltip("Reminder shown while the cursor is not locked.")]
    public GameObject cursorHintPanel;

    [Header("Inspection Panel")]
    [Tooltip("Card with the details of the inspected artwork.")]
    public GameObject inspectionPanel;
    [Tooltip("Artwork title.")]
    public TMP_Text inspectTitleLabel;
    [Tooltip("Artist and year.")]
    public TMP_Text inspectMetaLabel;
    [Tooltip("Short description of the artwork.")]
    public TMP_Text inspectDescriptionLabel;
    [Tooltip("Button that closes the card, same as E or Escape.")]
    public Button closeButton;

    private static readonly Color CrosshairIdle = new Color(1f, 1f, 1f, 0.85f);
    private static readonly Color CrosshairActive = new Color(0.95f, 0.78f, 0.35f, 1f);
    private static readonly Color CounterDone = new Color(0.75f, 0.92f, 0.65f, 1f);

    void OnEnable()
    {
        if (raycaster != null)
        {
            raycaster.OnHoverChanged += HandleHoverChanged;
            raycaster.OnInspectOpened += HandleInspectOpened;
            raycaster.OnInspectClosed += HandleInspectClosed;
            raycaster.OnInspectedCountChanged += HandleCountChanged;
        }

        if (teleportController != null)
        {
            teleportController.OnTeleported += SetCurrentZone;
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(OnCloseClicked);
        }
    }

    void OnDisable()
    {
        if (raycaster != null)
        {
            raycaster.OnHoverChanged -= HandleHoverChanged;
            raycaster.OnInspectOpened -= HandleInspectOpened;
            raycaster.OnInspectClosed -= HandleInspectClosed;
            raycaster.OnInspectedCountChanged -= HandleCountChanged;
        }

        if (teleportController != null)
        {
            teleportController.OnTeleported -= SetCurrentZone;
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(OnCloseClicked);
        }
    }

    void Start()
    {
        if (promptPanel != null) promptPanel.SetActive(false);
        if (inspectionPanel != null) inspectionPanel.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(true);
        UpdateCrosshair(false);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame && controlsPanel != null)
        {
            controlsPanel.SetActive(!controlsPanel.activeSelf);
        }

        if (cursorHintPanel != null && locomotion != null && raycaster != null)
        {
            bool showHint = !raycaster.IsInspecting && !locomotion.IsCursorLocked;
            if (cursorHintPanel.activeSelf != showHint)
            {
                cursorHintPanel.SetActive(showHint);
            }
        }
    }

    /// <summary>Called by the zone triggers and after a teleport. Empty names are ignored.</summary>
    public void SetCurrentZone(string zoneName)
    {
        if (zoneLabel != null && !string.IsNullOrEmpty(zoneName))
        {
            zoneLabel.text = zoneName;
        }
    }

    private void HandleHoverChanged(InteractableArtwork artwork)
    {
        bool hovering = artwork != null;
        UpdateCrosshair(hovering);

        if (promptPanel != null)
        {
            promptPanel.SetActive(hovering);
        }

        if (hovering && promptLabel != null)
        {
            string suffix = artwork.IsInspected ? " (Inspected)" : "";
            promptLabel.text = $"[E] Inspect - {artwork.title}{suffix}";
        }
    }

    private void HandleInspectOpened(InteractableArtwork artwork)
    {
        if (promptPanel != null) promptPanel.SetActive(false);
        if (crosshairRect != null) crosshairRect.gameObject.SetActive(false);

        if (inspectTitleLabel != null) inspectTitleLabel.text = artwork.title;
        if (inspectMetaLabel != null) inspectMetaLabel.text = $"{artwork.artist}  |  {artwork.year}";
        if (inspectDescriptionLabel != null) inspectDescriptionLabel.text = artwork.description;

        if (inspectionPanel != null) inspectionPanel.SetActive(true);
    }

    private void HandleInspectClosed()
    {
        if (inspectionPanel != null) inspectionPanel.SetActive(false);
        if (crosshairRect != null) crosshairRect.gameObject.SetActive(true);
        UpdateCrosshair(false);
    }

    /// <summary>Updates the counter, which turns green once every artwork has been inspected.</summary>
    private void HandleCountChanged(int count, int total)
    {
        if (counterLabel == null) return;
        counterLabel.text = $"{count} / {total} inspected";
        if (count >= total && total > 0)
        {
            counterLabel.color = CounterDone;
        }
    }

    private void OnCloseClicked()
    {
        if (raycaster != null)
        {
            raycaster.CloseInspection();
        }
    }

    /// <summary>Small white dot at rest, larger and gold when an artwork is targeted.</summary>
    private void UpdateCrosshair(bool active)
    {
        if (crosshairRect != null)
        {
            float size = active ? 14f : 8f;
            crosshairRect.sizeDelta = new Vector2(size, size);
        }
        if (crosshairImage != null)
        {
            crosshairImage.color = active ? CrosshairActive : CrosshairIdle;
        }
    }
}
