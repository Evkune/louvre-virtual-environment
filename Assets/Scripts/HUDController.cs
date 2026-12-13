using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class HUDController : MonoBehaviour
{
    [Header("References")]
    public PlayerLocomotion locomotion;
    public InteractionRaycaster raycaster;
    public TeleportController teleportController;

    [Header("Where Am I")]
    public TMP_Text zoneLabel;

    [Header("What Can I Do")]
    public RectTransform crosshairRect;
    public Image crosshairImage;
    public GameObject promptPanel;
    public TMP_Text promptLabel;
    public TMP_Text counterLabel;
    public GameObject controlsPanel;
    public GameObject cursorHintPanel;

    [Header("Inspection Panel")]
    public GameObject inspectionPanel;
    public TMP_Text inspectTitleLabel;
    public TMP_Text inspectMetaLabel;
    public TMP_Text inspectDescriptionLabel;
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
