using System;
using UnityEngine;

/// <summary>
/// Presents the existing garden HUD. Gameplay still owns every label, button and save.
/// Messages stay active in the hierarchy so the existing presenters can update them.
/// </summary>
public sealed class GardenHudFocus : MonoBehaviour
{
    public NativeGarden garden;
    public RectTransform currencyRow, navigationRow, selectedBed, taskChip, statusCard;
    public CanvasGroup statusVisibility, selectionVisibility, taskVisibility, weatherVisibility;
    public CanvasGroup waterVisibility, harvestVisibility;
    public UnityEngine.UI.Button taskButton;
    public RectTransform taskHitArea;
    [Min(1f)] public float messageSeconds = 3.8f;
    [Min(.01f)] public float fadeSeconds = .16f;

    /// <summary>
    /// Room on the left of the status text for an icon or a speaker portrait drawn by the map HUD.
    /// Runtime only; zero keeps the original layout. Changing it refits the card to the current message.
    /// </summary>
    public float StatusInsetLeft
    {
        get => statusInsetLeft;
        set { if (Mathf.Approximately(statusInsetLeft, value)) return; statusInsetLeft = value; FitStatusCard(); }
    }
    public float MessageVisibleSeconds => visibleSeconds;

    public bool IsStatusPersistent { get; private set; }
    public bool DrawerControlsSuppressed { get; private set; }
    // A separate presentation modal may share the same HUD suppression without opening the Chronicle.
    public bool PresentationModalOpen { get; set; }
    public float StatusOpacity => statusVisibility ? statusVisibility.alpha : 1f;

    static readonly string[] PersistentFragments = {
        "brakuje", "nie udało", "nie można", "nie ma poprawnego", "nie odpowiada",
        "przekracza limit", "błąd", "błędu", "nie zapis", "zegar się przestawił",
        "poczekaj, aż", "nieprawidł", "cannot", "error"
    };
    RectTransform[] navigationButtons;
    UnityEngine.UI.Text[] navigationTexts;
    RectTransform waterRect, harvestRect, weatherRect;
    RectTransform waterIcon, harvestIcon, speciesRect;
    UnityEngine.UI.Text waterText, harvestText;
    Transform drawerLayer, backdropLayer;
    string observedMessage;
    float visibleSeconds, statusInsetLeft;
    Vector2 previousSafeSize;
    bool listening, initialized;

    void Awake() => Initialize();

    void OnEnable()
    {
        Initialize();
        if (taskButton && !listening) { taskButton.onClick.AddListener(OpenChronicle); listening = true; }
        observedMessage = null;
        visibleSeconds = 0;
        if (statusVisibility) statusVisibility.alpha = 0;
    }

    void Initialize()
    {
        if (initialized || !garden) return;
        navigationButtons = new RectTransform[garden.tabs != null ? garden.tabs.Length : 0];
        navigationTexts = new UnityEngine.UI.Text[navigationButtons.Length];
        for (int i = 0; i < navigationButtons.Length; i++)
            if (garden.tabs[i]) {
                navigationButtons[i] = garden.tabs[i].transform as RectTransform;
                navigationTexts[i] = garden.tabs[i].GetComponentInChildren<UnityEngine.UI.Text>(true);
            }
        waterRect = garden.waterButton ? garden.waterButton.transform as RectTransform : null;
        harvestRect = garden.harvestButton ? garden.harvestButton.transform as RectTransform : null;
        weatherRect = garden.weatherButton ? garden.weatherButton.transform as RectTransform : null;
        waterText = garden.waterButton ? garden.waterButton.GetComponentInChildren<UnityEngine.UI.Text>(true) : null;
        harvestText = garden.harvestButton ? garden.harvestButton.GetComponentInChildren<UnityEngine.UI.Text>(true) : null;
        waterIcon = FirstIcon(garden.waterButton); harvestIcon = FirstIcon(garden.harvestButton);
        speciesRect = garden.changeSpeciesButton ? garden.changeSpeciesButton.transform as RectTransform : null;
        drawerLayer = garden.sheet ? garden.sheet.transform : null;
        var chronicle = garden.sheet ? garden.sheet.GetComponent<GardenChronicle>() : null;
        backdropLayer = chronicle && chronicle.backdrop ? chronicle.backdrop.transform : null;
        initialized = true;
    }

    static RectTransform FirstIcon(UnityEngine.UI.Button button)
    {
        if (!button) return null;
        foreach (var image in button.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            if (image.gameObject != button.gameObject && image.sprite) return image.rectTransform;
        return null;
    }

    public static bool IsPersistentMessage(string message)
    {
        if (string.IsNullOrEmpty(message)) return false;
        foreach (var fragment in PersistentFragments)
            if (message.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    public void OpenChronicle() { if (garden) garden.ShowTab(3); }

    void LateUpdate()
    {
        if (!garden || !garden.statusLabel) return;
        Initialize();
        if (garden.safeArea && (garden.safeArea.rect.size - previousSafeSize).sqrMagnitude > .25f) LayoutNow();
        bool drawer = (garden.sheet && garden.sheet.activeInHierarchy) || PresentationModalOpen;
        KeepPersistentUiAboveDrawers();
        DrawerControlsSuppressed = drawer;
        SetControls(selectionVisibility, !drawer);
        SetControls(taskVisibility, !drawer);
        SetControls(weatherVisibility, !drawer);
        SetControls(waterVisibility, !drawer);
        SetControls(harvestVisibility, !drawer);

        string message = garden.statusLabel.text;
        if (!string.Equals(observedMessage, message, StringComparison.Ordinal))
        {
            observedMessage = message;
            visibleSeconds = 0;
            IsStatusPersistent = IsPersistentMessage(message);
            FitStatusCard();
        }
        // A success written while a drawer is open is read after returning to the
        // garden. Failure messages remain visible until gameplay replaces them.
        if (!drawer || IsStatusPersistent) visibleSeconds += Time.unscaledDeltaTime;
        bool show = !string.IsNullOrEmpty(message) &&
            (IsStatusPersistent || (!drawer && visibleSeconds < messageSeconds));
        if (statusVisibility)
        {
            statusVisibility.alpha = Mathf.MoveTowards(statusVisibility.alpha, show ? 1 : 0,
                Time.unscaledDeltaTime / Mathf.Max(.01f, fadeSeconds));
            statusVisibility.interactable = false;
            statusVisibility.blocksRaycasts = false;
        }
    }

    static void SetControls(CanvasGroup group, bool visible)
    {
        if (!group) return;
        float alpha = visible ? 1 : 0;
        if (group.alpha != alpha) group.alpha = alpha;
        if (group.interactable != visible) group.interactable = visible;
        if (group.blocksRaycasts != visible) group.blocksRaycasts = visible;
    }

    /// <summary>Reflows the existing controls inside NativeGarden's safe area.</summary>
    public void LayoutNow()
    {
        Initialize();
        if (!garden || !garden.safeArea) return;
        previousSafeSize = garden.safeArea.rect.size;
        float width = Mathf.Min(514f, Mathf.Max(320f, previousSafeSize.x - 20f));
        float currencyFit = Mathf.Min(1, width / 514f);
        Place(currencyRow, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -10), new Vector2(514, 64));
        if (currencyRow) currencyRow.localScale = Vector3.one * currencyFit;
        Place(navigationRow, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 4), new Vector2(width, 64));
        if (navigationButtons != null)
            for (int i = 0; i < navigationButtons.Length; i++) {
                Place(navigationButtons[i], Vector2.one * .5f, Vector2.one * .5f,
                    new Vector2((i + .5f - navigationButtons.Length * .5f) * width / navigationButtons.Length, 0),
                    new Vector2(width / navigationButtons.Length - 6, 64));
                if (navigationTexts[i]) navigationTexts[i].rectTransform.sizeDelta = new Vector2(width / navigationButtons.Length - 12, 24);
            }
        float actionWidth = (width - 12f) * .5f;
        Place(waterRect, new Vector2(.5f, 0), Vector2.one * .5f, new Vector2(-(actionWidth + 12f) * .5f, 104), new Vector2(actionWidth, 64));
        Place(harvestRect, new Vector2(.5f, 0), Vector2.one * .5f, new Vector2((actionWidth + 12f) * .5f, 104), new Vector2(actionWidth, 64));
        Place(selectedBed, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 141), new Vector2(width, 52));
        if (garden.bedLabel) garden.bedLabel.rectTransform.sizeDelta = new Vector2(width - (speciesRect ? 110 : 28), 24);
        if (garden.actionLabel) garden.actionLabel.rectTransform.sizeDelta = new Vector2(width - 28, 23);
        if (speciesRect) speciesRect.anchoredPosition = new Vector2(width * .5f - 49, 4);

        float taskWidth = width - 112;
        Place(taskChip, new Vector2(.5f, 1), Vector2.one * .5f, new Vector2(-56, -112), new Vector2(taskWidth, 44));
        if (taskHitArea) { taskHitArea.anchorMin = taskHitArea.anchorMax = Vector2.one * .5f; taskHitArea.anchoredPosition = Vector2.zero; taskHitArea.sizeDelta = new Vector2(taskWidth, 64); }
        if (garden.journal && garden.journal.progressHint)
            garden.journal.progressHint.rectTransform.sizeDelta = new Vector2(taskWidth - 16, 40);
        Place(weatherRect, new Vector2(.5f, 1), Vector2.one * .5f, new Vector2(width * .5f - 50, -112), new Vector2(100, 64));
        Place(statusCard, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -154), new Vector2(width - 20, 58));
        if (garden.statusLabel) garden.statusLabel.rectTransform.sizeDelta = new Vector2(width - 42, 52);
        if (waterText) waterText.rectTransform.sizeDelta = new Vector2(actionWidth - 72, 56);
        if (harvestText) harvestText.rectTransform.sizeDelta = new Vector2(actionWidth - 72, 56);
        if (waterIcon) waterIcon.anchoredPosition = new Vector2(-(actionWidth * .5f - 34), 0);
        if (harvestIcon) harvestIcon.anchoredPosition = new Vector2(-(actionWidth * .5f - 34), 0);
        FitStatusCard();
        KeepPersistentUiAboveDrawers();
    }

    /// <summary>
    /// The source Chronicle's full-screen backdrop blocks world taps. Its sibling
    /// order must not also block the persistent garden navigation or basket.
    /// Called by the installer so the order is saved, and when drawers open.
    /// </summary>
    public void KeepPersistentUiAboveDrawers()
    {
        Initialize();
        if (!drawerLayer) return;
        BringAboveDrawer(navigationRow);
        BringAboveDrawer(currencyRow);
    }

    void BringAboveDrawer(RectTransform row)
    {
        if (!row || row.parent != drawerLayer.parent) return;
        int overlayIndex = drawerLayer.GetSiblingIndex();
        if (backdropLayer && backdropLayer.parent == row.parent)
            overlayIndex = Mathf.Max(overlayIndex, backdropLayer.GetSiblingIndex());
        if (row.GetSiblingIndex() <= overlayIndex) row.SetAsLastSibling();
    }

    void FitStatusCard()
    {
        if (!statusCard || !garden || !garden.statusLabel) return;
        var rect = garden.statusLabel.rectTransform;
        rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
        rect.pivot = Vector2.one * .5f;
        // Width follows the card (LayoutNow: card - 22) minus the optional inset, before measuring the height.
        rect.sizeDelta = new Vector2(statusCard.sizeDelta.x - 22 - statusInsetLeft, rect.sizeDelta.y);
        float height = Mathf.Clamp(garden.statusLabel.preferredHeight + 12, 58, 112);
        statusCard.sizeDelta = new Vector2(statusCard.sizeDelta.x, height);
        rect.anchoredPosition = new Vector2(statusInsetLeft * .5f, 0);
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, height - 8);
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        if (!rect) return;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    void OnDisable()
    {
        if (taskButton && listening) taskButton.onClick.RemoveListener(OpenChronicle);
        listening = false;
        SetControls(selectionVisibility, true); SetControls(taskVisibility, true);
        SetControls(weatherVisibility, true); SetControls(waterVisibility, true); SetControls(harvestVisibility, true);
        if (statusVisibility) { statusVisibility.alpha = 1; statusVisibility.interactable = false; statusVisibility.blocksRaycasts = false; }
        DrawerControlsSuppressed = false;
    }
}
