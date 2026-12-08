using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// TÚI ĐỒ + TRANG BỊ + LINH THẠCH.
    ///
    /// THIẾT KẾ DỮ LIỆU:
    ///   - `slots[0..capacity)` là các ô túi (ItemStack = itemId + count).
    ///   - Trang bị tách riêng: vũ khí/pháp bảo chính, công pháp chủ tu, 2 công pháp phụ.
    ///   - Nguyên liệu luyện đan KHÔNG có mảng riêng: tìm theo category trong slots.
    ///
    /// TỐI ƯU:
    ///   - ItemStack là struct ⇒ 60 ô = 60 × (8+4) byte trên heap mảng duy nhất.
    ///   - Tra cứu ItemSO qua GameBalance.GetItem (Dictionary). Không Resources.Load runtime.
    ///   - Khi cộng/trừ nhiều ô, chỉ phát 1 sự kiện ItemChanged tổng (tránh UI rebuild 60 lần).
    /// </summary>
    public class InventorySystem : MonoBehaviour
    {
        public const int MaxSlots = 60;

        [Header("Tham chiếu")]
        [SerializeField] private GameBalance balance;
        [SerializeField] private CharacterStats playerStats;

        [Header("Cấu hình")]
        [SerializeField] private int capacity = 60;

        // ----- Dữ liệu -----
        [SerializeField] private ItemStack[] slots = new ItemStack[MaxSlots];
        [SerializeField] private int spiritStones;
        [SerializeField] private string equippedWeaponId;
        [SerializeField] private int equippedWeaponQuality = -1;
        [SerializeField] private string equippedManualId;
        [SerializeField] private string[] equippedSupportManualIds = new string[2];

        // ----- Cache cho lệnh CanCraft (dictionary tạm, dựng lại khi có thay đổi) -----
        private readonly Dictionary<string, int> _countCache = new Dictionary<string, int>(64);
        private bool _countDirty = true;

        public int Capacity => capacity;
        public int SpiritStones => spiritStones;
        public ItemStack[] Slots => slots;
        public string EquippedWeaponId => equippedWeaponId;
        public string EquippedManualId => equippedManualId;
        public CharacterStats PlayerStats => playerStats;

        public event Action InventoryChanged;

        // ==================================================================

        private void Awake()
        {
            if (balance == null) balance = GameManager.Instance != null ? GameManager.Instance.Balance : GameBalance.LoadOrDefault(null);
            if (playerStats == null) playerStats = GetComponent<CharacterStats>();
            if (playerStats == null) playerStats = FindObjectOfType<CharacterStats>();
        }

        /// <summary>Gọi sau SaveManager.LoadGame: áp trang bị hiện có + tạo túi nếu người chơi mới.</summary>
        public void InitializeFromSave()
        {
            if (spiritStones == 0 && balance != null) spiritStones = balance.startingSpiritStones;

            // Người chơi mới: chưa có item nào.
            bool empty = true;
            for (int i = 0; i < capacity; i++)
                if (!slots[i].IsEmpty) { empty = false; break; }

            if (empty && balance != null && balance.startingItems != null)
                for (int i = 0; i < balance.startingItems.Count; i++)
                {
                    var s = balance.startingItems[i];
                    if (!s.IsEmpty) AddItem(s.itemId, s.count, silent: true);
                }

            ReapplyEquipment();
            RaiseChanged();
        }

        // ------------------------------------------------------------------
        //  CỘNG / TRỪ VẬT PHẨM
        // ------------------------------------------------------------------

        /// <summary>
        /// Thêm vật phẩm, tự gộp vào ô còn chỗ. Trả về số lượng THỰC SỰ thêm được
        /// (có thể &lt; count nếu túi đầy — người chơi cần được báo).
        /// </summary>
        public int AddItem(string itemId, int count, bool silent = false, int quality = -1)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return 0;
            ItemSO def = balance != null ? balance.GetItem(itemId) : null;
            int maxStack = def != null ? Mathf.Max(1, def.maxStack) : 99;

            int remaining = count;

            // 1. Gộp vào ô đang có cùng item VÀ cùng phẩm chất.
            for (int i = 0; i < capacity && remaining > 0; i++)
            {
                if (slots[i].itemId != itemId) continue;
                if (!SameQualityGroup(slots[i].quality, quality)) continue;
                int space = maxStack - slots[i].count;
                if (space <= 0) continue;
                int add = Mathf.Min(space, remaining);
                slots[i].count += add;
                remaining -= add;
            }

            // 2. Tìm ô trống.
            for (int i = 0; i < capacity && remaining > 0; i++)
            {
                if (!slots[i].IsEmpty) continue;
                int add = Mathf.Min(maxStack, remaining);
                slots[i] = new ItemStack(itemId, add, quality);
                remaining -= add;
            }

            int added = count - remaining;
            if (added > 0)
            {
                _countDirty = true;
                if (!silent)
                {
                    EventBus.RaiseItemAdded(itemId, added);
                    if (def != null) EventBus.RaiseToast($"Nhận {def.displayName} ×{added}");
                }
                RaiseChanged();
            }
            else if (!silent)
            {
                EventBus.RaiseToast("Túi đồ đã đầy!");
            }
            return added;
        }

        /// <summary>Trừ vật phẩm (dùng cho luyện đan / nâng cấp). Không trừ nếu không đủ.</summary>
        public bool RemoveItem(string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return false;
            if (CountItem(itemId) < count) return false;

            int remaining = count;
            // Trừ từ ô cuối cùng trước để giữ ô "đầy" ở đầu (gộp gọn).
            for (int i = capacity - 1; i >= 0 && remaining > 0; i--)
            {
                if (slots[i].itemId != itemId) continue;
                int take = Mathf.Min(slots[i].count, remaining);
                slots[i].count -= take;
                remaining -= take;
                if (slots[i].count <= 0) slots[i] = ItemStack.Empty;
            }

            _countDirty = true;
            EventBus.RaiseItemRemoved(itemId, count);
            RaiseChanged();
            return true;
        }

        public int CountItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;
            int total = 0;
            for (int i = 0; i < capacity; i++)
                if (slots[i].itemId == itemId) total += slots[i].count;
            return total;
        }

        /// <summary>Hai ô được gộp khi cùng phẩm hoặc một trong hai dùng phẩm mặc định (−1).</summary>
        private static bool SameQualityGroup(int a, int b) => a == b || a < 0 || b < 0;

        /// <summary>Bản Dictionary chỉ đọc cho RecipeSO.CanCraft (dựng lại khi cần).</summary>
        public IReadOnlyDictionary<string, int> CountsById()
        {
            if (_countDirty)
            {
                _countCache.Clear();
                for (int i = 0; i < capacity; i++)
                {
                    if (slots[i].IsEmpty) continue;
                    _countCache.TryGetValue(slots[i].itemId, out int c);
                    _countCache[slots[i].itemId] = c + slots[i].count;
                }
                _countDirty = false;
            }
            return _countCache;
        }

        public void AddSpiritStones(int amount)
        {
            spiritStones = Mathf.Max(0, spiritStones + amount);
            EventBus.RaiseSpiritStoneChanged(spiritStones);
            RaiseChanged();
        }

        public bool SpendSpiritStones(int amount)
        {
            if (spiritStones < amount) return false;
            spiritStones -= amount;
            EventBus.RaiseSpiritStoneChanged(spiritStones);
            RaiseChanged();
            return true;
        }

        // ------------------------------------------------------------------
        //  SỬ DỤNG ĐAN DƯỢC
        // ------------------------------------------------------------------

        /// <summary>Bấm "Dùng" trên một ô túi. Trả về true nếu có hiệu lực.</summary>
        public bool UseItem(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= capacity) return false;
            ItemStack stack = slots[slotIndex];
            if (stack.IsEmpty) return false;

            ItemSO def = balance != null ? balance.GetItem(stack.itemId) : null;
            if (def == null || !def.IsConsumable) return false;

            bool used = ApplyConsumable(def);
            if (!used) return false;

            slots[slotIndex].count--;
            if (slots[slotIndex].count <= 0) slots[slotIndex] = ItemStack.Empty;
            _countDirty = true;
            RaiseChanged();
            return true;
        }

        private bool ApplyConsumable(ItemSO def)
        {
            switch (def.consumable)
            {
                case ConsumableKind.HealHealth:
                    if (playerStats == null) return false;
                    playerStats.Heal(playerStats.GetStat(StatType.MaxHealth) * def.healPercent);
                    EventBus.RaiseToast($"Dùng {def.displayName}: hồi {def.healPercent * 100f:0}% khí huyết.");
                    return true;

                case ConsumableKind.HealSpirit:
                    if (playerStats == null) return false;
                    playerStats.RestoreSpirit(playerStats.GetStat(StatType.MaxSpirit) * def.healPercent);
                    EventBus.RaiseToast($"Dùng {def.displayName}: hồi linh lực.");
                    return true;

                case ConsumableKind.BoostCultivation:
                    if (GameManager.Instance != null && GameManager.Instance.Cultivation != null)
                    {
                        GameManager.Instance.Cultivation.AddCultivation(def.cultivationBoost);
                        EventBus.RaiseToast($"Dùng {def.displayName}: +{def.cultivationBoost:0} tu vi.");
                        return true;
                    }
                    return false;

                case ConsumableKind.CureDaoThuong:
                    if (PlayerStatusEffects.Instance != null)
                    {
                        PlayerStatusEffects.Instance.CureDaoThuong();
                        EventBus.RaiseToast("Đạo Thương đã được chữa lành.");
                        return true;
                    }
                    return false;

                case ConsumableKind.BreakthroughPill:
                    if (PlayerStatusEffects.Instance != null)
                    {
                        // Cộng dồn để độ kiếp tiêu thụ một lần.
                        PlayerStatusEffects.Instance.AddBreakthroughPills(1);
                        EventBus.RaiseToast("Đan Phá Cảnh đã nạp vào kho, sẽ tự dùng khi độ kiếp.");
                        return true;
                    }
                    return false;
            }
            return false;
        }

        // ------------------------------------------------------------------
        //  TRANG BỊ
        // ------------------------------------------------------------------

        /// <summary>
        /// Trang bị vũ khí/pháp bảo từ ô túi. Tự gỡ modifier cũ, áp modifier mới,
        /// cập nhật số phi kiếm nếu có bonusFlyingSwords.
        /// </summary>
        public bool EquipWeapon(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= capacity) return false;
            ItemStack stack = slots[slotIndex];
            if (stack.IsEmpty) return false;

            ItemSO def = balance != null ? balance.GetItem(stack.itemId) : null;
            if (def == null || !def.IsEquipment) return false;

            // Tháo cũ.
            ItemSO old = balance.GetItem(equippedWeaponId);
            if (old != null && playerStats != null) old.RemoveFrom(playerStats);

            equippedWeaponId = stack.itemId;
            equippedWeaponQuality = stack.quality;
            if (playerStats != null)
            {
                def.ApplyTo(playerStats, stack.quality);
                var swords = playerStats.GetComponent<FlyingSwordController>();
                if (swords != null) swords.SetBonusSwords(def.bonusFlyingSwords);
            }

            _countDirty = true;
            RaiseChanged();
            EventBus.RaiseToast($"Đã trang bị {def.displayName}.");
            return true;
        }

        public bool EquipManual(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= capacity) return false;
            ItemStack stack = slots[slotIndex];
            if (stack.IsEmpty) return false;

            // Công pháp lưu dưới dạng ItemSO có manualId — map sang ManualSO qua balance.
            ManualSO manual = balance != null ? balance.GetManual(stack.itemId) : null;
            if (manual == null) return false;

            ManualSO old = balance.GetManual(equippedManualId);
            if (old != null && playerStats != null) old.RemovePassives(playerStats);

            equippedManualId = stack.itemId;
            if (playerStats != null) manual.ApplyPassives(playerStats);

            if (GameManager.Instance != null && GameManager.Instance.Cultivation != null)
                GameManager.Instance.Cultivation.SetManualMultiplier(manual.cultivationMultiplier);

            RaiseChanged();
            EventBus.RaiseToast($"Đã tham ngộ {manual.displayName}.");
            return true;
        }

        public void ReapplyEquipment()
        {
            if (playerStats == null) return;
            // Không ClearModifiers toàn bộ: buff/đan dược tạm thời phải còn.
            // Gỡ theo nguồn (ItemSO / ManualSO) là đủ và chính xác.
            ItemSO weapon = balance != null ? balance.GetItem(equippedWeaponId) : null;
            weapon?.ApplyTo(playerStats, equippedWeaponQuality);
            ManualSO manual = balance != null ? balance.GetManual(equippedManualId) : null;
            manual?.ApplyPassives(playerStats);
        }

        // ------------------------------------------------------------------
        //  SAVE / LOAD
        // ------------------------------------------------------------------

        public InventoryState Capture()
        {
            var state = new InventoryState
            {
                Capacity = capacity,
                SpiritStones = spiritStones,
                EquippedWeaponId = equippedWeaponId,
                EquippedWeaponQuality = equippedWeaponQuality,
                EquippedManualId = equippedManualId,
                SupportManualIds = equippedSupportManualIds,
                Items = new List<ItemStack>(capacity),
            };

            for (int i = 0; i < capacity; i++)
                if (!slots[i].IsEmpty) state.Items.Add(slots[i]);
            return state;
        }

        public void Restore(InventoryState state)
        {
            if (state == null) return;
            capacity = Mathf.Clamp(state.Capacity <= 0 ? MaxSlots : state.Capacity, 1, MaxSlots);

            for (int i = 0; i < slots.Length; i++) slots[i] = ItemStack.Empty;
            if (state.Items != null)
                for (int i = 0; i < state.Items.Count && i < capacity; i++)
                    slots[i] = state.Items[i];

            spiritStones = Mathf.Max(0, state.SpiritStones);
            equippedWeaponId = state.EquippedWeaponId;
            equippedWeaponQuality = state.EquippedWeaponQuality;
            equippedManualId = state.EquippedManualId;
            equippedSupportManualIds = state.SupportManualIds ?? new string[2];
            _countDirty = true;
            ReapplyEquipment();
            RaiseChanged();
        }

        private void RaiseChanged()
        {
            InventoryChanged?.Invoke();
        }
    }

    [Serializable]
    public class InventoryState
    {
        public int Capacity = 60;
        public List<ItemStack> Items = new List<ItemStack>();
        public int SpiritStones;
        public string EquippedWeaponId;
        public int EquippedWeaponQuality = -1;
        public string EquippedManualId;
        public string[] SupportManualIds = new string[2];
    }
}
