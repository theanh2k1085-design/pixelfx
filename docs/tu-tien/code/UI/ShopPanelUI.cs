using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TuTien
{
    /// <summary>
    /// PANEL CỬA HÀNG — hiển thị ShopSystem.ShopEntry[] đã cấu hình trong Inspector.
    ///
    /// TỐI ƯU: dựng slot 1 lần khi mở (thường < 12 món), giá chỉ tính lại khi Changed
    /// hoặc khi mở panel — không Update().
    ///
    /// GẮN: Canvas_Panels/Panel_Shop (CanvasGroup).
    ///   - shop: component ShopSystem
    ///   - slotContainer: Transform chứa slot (VerticalLayoutGroup)
    ///   - slotPrefab: prefab "ShopSlot" (Button + TMP tên + TMP giá + Image icon)
    /// </summary>
    public class ShopPanelUI : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private ShopSystem shop;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Transform slotContainer;
        [SerializeField] private GameObject slotPrefab;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text stoneText;
        [SerializeField] private TMP_Text feedbackText;

        private readonly System.Collections.Generic.List<GameObject> _spawned =
            new System.Collections.Generic.List<GameObject>(16);

        // Chống đệ quy: Buy() → shop.Changed → Refresh() → BuildList() khi đang trong callback
        // của chính Button vừa bị Destroy. Ta chỉ đánh dấu "cần dựng lại" rồi dựng ở LateUpdate.
        private bool _rebuildQueued;
        private bool _building;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            Hide();
        }

        private void OnEnable()
        {
            if (shop != null) shop.Changed += Refresh;
            EventBus.SpiritStoneChanged += OnStonesChanged;
        }

        private void OnDisable()
        {
            if (shop != null) shop.Changed -= Refresh;
            EventBus.SpiritStoneChanged -= OnStonesChanged;
        }

        private void OnStonesChanged(int total)
        {
            if (stoneText != null) stoneText.text = $"Linh thạch: {HudController.FormatNumber(total)}";
            RefreshPricesOnly();
        }

        // ------------------------------------------------------------------

        public void Open()
        {
            if (shop == null) shop = FindObjectOfType<ShopSystem>();
            if (shop == null) { EventBus.RaiseToast("Chưa có ShopSystem trong scene."); return; }

            gameObject.SetActive(true);
            if (canvasGroup != null) { canvasGroup.alpha = 1f; canvasGroup.blocksRaycasts = true; canvasGroup.interactable = true; }

            BuildList();
            RefreshHeader();
        }

        public void Close()
        {
            Hide();
        }

        private void Hide()
        {
            if (canvasGroup != null) { canvasGroup.alpha = 0f; canvasGroup.blocksRaycasts = false; canvasGroup.interactable = false; }
            gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------

        private void BuildList()
        {
            if (_building) { _rebuildQueued = true; return; }
            _building = true;
            try { BuildListInternal(); }
            finally { _building = false; }
        }

        private void BuildListInternal()
        {
            if (slotPrefab == null || slotContainer == null)
            {
                Debug.LogWarning("[ShopPanelUI] Chưa gán slotPrefab/slotContainer.");
                return;
            }

            // Xoá slot cũ.
            for (int i = _spawned.Count - 1; i >= 0; i--)
                if (_spawned[i] != null) Destroy(_spawned[i]);
            _spawned.Clear();

            ShopSystem.ShopEntry[] entries = shop.Entries;
            if (entries == null) return;

            for (int i = 0; i < entries.Length; i++)
            {
                ShopSystem.ShopEntry entry = entries[i];
                if (entry == null || entry.item == null) continue;

                GameObject go = Instantiate(slotPrefab, slotContainer);
                _spawned.Add(go);

                // Gán text/icon nếu prefab có component tương ứng.
                var labels = go.GetComponentsInChildren<TMP_Text>(true);
                // Thứ tự quy ước: [0] tên, [1] giá, [2] tồn kho (nếu có).
                if (labels.Length > 0) labels[0].text = entry.item.displayName;
                if (labels.Length > 1) labels[1].text = shop.PriceOf(entry) + " linh thạch";
                if (labels.Length > 2)
                {
                    labels[2].text = entry.stockLimit >= 0
                        ? $"Còn {Mathf.Max(0, entry.stockLimit - entry.soldCount)}"
                        : string.Empty;
                }

                var icon = go.GetComponentInChildren<Image>();
                if (icon != null && entry.item.icon != null) icon.sprite = entry.item.icon;

                var btn = go.GetComponent<Button>();
                if (btn != null)
                {
                    ShopSystem.ShopEntry captured = entry;
                    btn.onClick.AddListener(() => Buy(captured));
                }
            }

            Refresh();
        }

        private void LateUpdate()
        {
            if (!_rebuildQueued) return;
            _rebuildQueued = false;
            if (isActiveAndEnabled) BuildList();
        }

        private void Buy(ShopSystem.ShopEntry entry)
        {
            bool ok = shop.Buy(entry);
            if (feedbackText != null)
            {
                feedbackText.text = ok
                    ? $"Đã mua {entry.item.displayName}."
                    : "Không đủ điều kiện mua.";
                feedbackText.color = ok ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 0.5f, 0.4f);
            }
            // shop.Changed sẽ gọi Refresh() qua event.
        }

        private void Refresh()
        {
            if (shop == null || !gameObject.activeSelf) return;
            _rebuildQueued = true;   // dựng lại ở LateUpdate — an toàn khi event phát từ trong Button
        }

        private void RefreshPricesOnly()
        {
            if (shop == null || slotContainer == null) return;
            var entries = shop.Entries;
            if (entries == null) return;

            int idx = 0;
            for (int i = 0; i < entries.Length && idx < _spawned.Count; i++)
            {
                if (entries[i] == null || entries[i].item == null) continue;
                GameObject go = _spawned[idx++];
                if (go == null) continue;
                var labels = go.GetComponentsInChildren<TMP_Text>(true);
                if (labels.Length > 1) labels[1].text = shop.PriceOf(entries[i]) + " linh thạch";
                var btn = go.GetComponent<Button>();
                if (btn != null) btn.interactable = shop.CanBuy(entries[i], out _);
            }
        }

        private void RefreshHeader()
        {
            if (stoneText != null && shop != null)
            {
                var inv = GameManager.Instance != null ? GameManager.Instance.Inventory : FindObjectOfType<InventorySystem>();
                if (inv != null) stoneText.text = $"Linh thạch: {HudController.FormatNumber(inv.SpiritStones)}";
            }
        }
    }
}
