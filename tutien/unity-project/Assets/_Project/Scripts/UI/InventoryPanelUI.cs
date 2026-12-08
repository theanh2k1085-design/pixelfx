using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TuTien
{
    /// <summary>
    /// PANEL TÚI ĐỒ (60 ô) — sinh slot 1 lần, update theo EventBus.
    ///
    /// TỐI ƯU:
    ///   - SlotPrefab được Instantiate đúng 60 lần lúc Awake rồi tái dùng (không Destroy/Instantiate
    ///     mỗi lần mở túi — đây là nguồn giật phổ biến của các game mobile).
    ///   - Chỉ update ô có dữ liệu thay đổi: dùng so sánh itemId/quality/count với cache.
    ///   - Icon lấy từ ItemSO.icon (atlas UI) ⇒ draw call gộp.
    ///
    /// GẮN: Panel_Inventory (CanvasGroup). Kéo SlotPrefab (InventorySlotUI) + Content transform.
    /// </summary>
    public class InventoryPanelUI : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private GameObject slotPrefab;
        [SerializeField] private Transform content;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button useButton;

        [Header("Lọc")]
        [SerializeField] private Toggle[] categoryToggles;   // 0 = Tất cả, 1..5 = theo ItemCategory

        [Header("Thông tin")]
        [SerializeField] private TMP_Text capacityText;
        [SerializeField] private TMP_Text stoneText;

        private readonly List<SlotView> _slots = new List<SlotView>(64);
        private InventorySystem _inventory;
        private int _filter = -1;          // −1 = tất cả
        private int _selectedSlot = -1;

        /// <summary>Cặp component + cache để so sánh.</summary>
        private class SlotView
        {
            public GameObject Root;
            public Image Icon;
            public Image Frame;
            public TMP_Text Count;
            public Button Button;
            public string CachedId;
            public int CachedQuality;
            public int CachedCount;
            public int Index;
        }

        // ------------------------------------------------------------------

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (content == null) content = transform;

            BuildSlots();
            Hide();
        }

        private void OnEnable()
        {
            EventBus.ItemAdded += HandleItemChanged;
            EventBus.ItemRemoved += HandleItemChanged;
            EventBus.SpiritStoneChanged += HandleStones;

            if (categoryToggles != null)
                for (int i = 0; i < categoryToggles.Length; i++)
                {
                    int captured = i - 1; // 0 = all
                    if (categoryToggles[i] != null)
                        categoryToggles[i].onValueChanged.AddListener(isOn => { if (isOn) SetFilter(captured); });
                }
        }

        private void OnDisable()
        {
            EventBus.ItemAdded -= HandleItemChanged;
            EventBus.ItemRemoved -= HandleItemChanged;
            EventBus.SpiritStoneChanged -= HandleStones;
        }

        private void HandleItemChanged(string id, int delta) => Refresh();
        private void HandleStones(int total) => RefreshHeader();

        private static InventorySystem ResolveInventory()
        {
            if (GameManager.Instance != null && GameManager.Instance.Inventory != null)
                return GameManager.Instance.Inventory;
            return FindObjectOfType<InventorySystem>();
        }

        // ------------------------------------------------------------------
        //  SINH SLOT
        // ------------------------------------------------------------------

        private void BuildSlots()
        {
            if (slotPrefab == null || content == null)
            {
                Debug.LogWarning("[InventoryPanelUI] Chưa gán slotPrefab hoặc content.");
                return;
            }

            // GridLayoutGroup tự sắp 60 ô. Nếu dùng ScrollRect, Content cần thêm
            // ContentSizeFitter hoặc tự tính height = rows × (cell + spacing).
            for (int i = 0; i < InventorySystem.MaxSlots; i++)
            {
                GameObject go = Instantiate(slotPrefab, content);
                go.name = $"Slot_{i:00}";
                var view = new SlotView
                {
                    Root = go,
                    Icon = go.transform.Find("Icon")?.GetComponent<Image>(),
                    Frame = go.transform.Find("Frame")?.GetComponent<Image>(),
                    Count = go.transform.Find("Count")?.GetComponent<TMP_Text>(),
                    Button = go.GetComponent<Button>(),
                    Index = i,
                };
                if (view.Button != null)
                {
                    int captured = i;
                    view.Button.onClick.AddListener(() => OnSlotClicked(captured));
                }
                _slots.Add(view);
            }
        }

        // ------------------------------------------------------------------
        //  MỞ/ĐÓNG & LỌC
        // ------------------------------------------------------------------

        public void Open()
        {
            _inventory = ResolveInventory();
            if (_inventory == null)
            {
                EventBus.RaiseToast("Không tìm thấy hệ thống túi đồ.");
                return;
            }
            gameObject.SetActive(true);
            if (canvasGroup != null) { canvasGroup.alpha = 1f; canvasGroup.blocksRaycasts = true; canvasGroup.interactable = true; }
            Refresh();
        }

        public void Close()
        {
            _selectedSlot = -1;
            Hide();
        }

        private void Hide()
        {
            if (canvasGroup != null) { canvasGroup.alpha = 0f; canvasGroup.blocksRaycasts = false; canvasGroup.interactable = false; }
            gameObject.SetActive(false);
        }

        public void SetFilter(int category)
        {
            _filter = category;
            Refresh();
        }

        // ------------------------------------------------------------------
        //  VẼ LẠI
        // ------------------------------------------------------------------

        private void Refresh()
        {
            if (_inventory == null) return;
            if (!gameObject.activeSelf) return;

            ItemStack[] slots = _inventory.Slots;
            int used = 0;

            for (int i = 0; i < _slots.Count && i < slots.Length; i++)
            {
                SlotView v = _slots[i];
                ItemStack stack = slots[i];
                ItemSO def = stack.IsEmpty ? null : GameBalance.Instance?.GetItem(stack.itemId);

                // Lọc theo category.
                bool visible = _filter < 0 || (def != null && (int)def.category == _filter);
                if (!stack.IsEmpty) used++;

                v.Root.SetActive(visible);
                if (!visible) continue;

                // Chỉ update khi dữ liệu thực đổi.
                if (v.CachedId != stack.itemId || v.CachedQuality != stack.quality || v.CachedCount != stack.count)
                {
                    v.CachedId = stack.itemId;
                    v.CachedQuality = stack.quality;
                    v.CachedCount = stack.count;

                    if (v.Icon != null)
                    {
                        v.Icon.enabled = def != null && def.icon != null;
                        if (def != null) v.Icon.sprite = def.icon;
                    }
                    if (v.Frame != null && def != null)
                        v.Frame.color = QualityColors.Get(stack.ResolveQuality(def));
                    if (v.Count != null)
                        v.Count.text = stack.count > 1 ? stack.count.ToString() : string.Empty;
                }

                // Viền chọn.
                if (v.Button != null)
                {
                    var colors = v.Button.colors;
                    colors.normalColor = i == _selectedSlot ? new Color(1f, 0.85f, 0.3f, 1f) : Color.white;
                    v.Button.colors = colors;
                }
            }

            RefreshHeader();

            if (capacityText != null) capacityText.text = $"Túi: {used}/{_inventory.Capacity}";
        }

        private void RefreshHeader()
        {
            if (_inventory == null) return;
            if (stoneText != null)
                stoneText.text = $"Linh thạch: {HudController.FormatNumber(_inventory.SpiritStones)}";

        }

        // ------------------------------------------------------------------
        //  TƯƠNG TÁC
        // ------------------------------------------------------------------

        private void OnSlotClicked(int index)
        {
            if (_inventory == null) return;
            ItemStack stack = _inventory.Slots[index];
            if (stack.IsEmpty) { _selectedSlot = -1; Refresh(); return; }

            _selectedSlot = index;
            ItemSO def = GameBalance.Instance?.GetItem(stack.itemId);
            if (def != null) EventBus.RaiseToast($"{def.displayName} ×{stack.count} — {def.description}");

            // Đan dược: bấm 2 lần (hoặc nút Use) để dùng. Pháp bảo: bấm để trang bị.
            if (def != null && def.IsConsumable && useButton != null) useButton.gameObject.SetActive(true);
            else if (def != null && def.IsEquipment)
            {
                if (_inventory.EquipWeapon(index)) Refresh();
            }

            Refresh();
        }

        /// <summary>Gắn vào nút "Dùng" của panel.</summary>
        public void UseSelected()
        {
            if (_inventory == null || _selectedSlot < 0) return;
            if (_inventory.UseItem(_selectedSlot)) Refresh();
        }
    }
}
