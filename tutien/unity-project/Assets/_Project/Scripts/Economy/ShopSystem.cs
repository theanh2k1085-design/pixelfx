using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// CỬA HÀNG LINH THẠCH — nơi đốt linh thạch end-game (nguồn tiêu tiền quan trọng nhất).
    ///
    /// GIAI ĐOẠN 1 (bản này) — mua bằng linh thạch:
    ///   - Đan hồi huyết / đan tu vi: giá = basePrice × 1.35^số_đã_mua (lạm phát theo lượt mua).
    ///   - Bí tịch: mỗi bí tịch chỉ mua 1 lần, giá cố định theo phẩm chất.
    ///   - Nguyên liệu luyện đan: giá theo cấp dược liệu.
    ///
    /// KHÔNG dùng IAP thật (không có SDK) — đây là shop trong game, tiền tệ là linh thạch kiếm được.
    /// Nếu sau này thêm IAP, chỉ cần thêm 1 ShopEntry.PurchaseMode.Iap và xử lý ở mã nhận callback.
    ///
    /// GẮN: GameObject "ShopSystem" trong scene === SYSTEMS ===. Gán GameBalance + InventorySystem.
    /// </summary>
    public class ShopSystem : MonoBehaviour
    {
        [Serializable]
        public class ShopEntry
        {
            public ItemSO item;
            [Tooltip("Giá gốc (linh thạch). Bí tịch để 500–5000; đan 20–200; dược liệu 5–40.")]
            public int basePrice = 50;
            [Tooltip("Giá tăng mỗi lần mua: giá = basePrice × (1 + inflationPerPurchase × số đã mua).")]
            public float inflationPerPurchase = 0.0f;
            [Tooltip("Giới hạn số lần mua (−1 = vô hạn; 1 = bí tịch duy nhất).")]
            public int stockLimit = -1;
            [Tooltip("Cấp luyện đan tối thiểu để thấy món này (0 = luôn thấy).")]
            public int requiredAlchemyLevel;
            [HideInInspector] public int soldCount;
        }

        [Header("Tham chiếu")]
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private GameBalance balance;

        [Header("Danh mục (gán trong Inspector)")]
        [SerializeField] private ShopEntry[] entries;

        public ShopEntry[] Entries => entries;
        public event Action Changed;   // UI nghe để vẽ lại (đơn giản hơn EventBus cho phạm vi 1 panel)

        private void Awake()
        {
            if (inventory == null) inventory = GameManager.Instance != null ? GameManager.Instance.Inventory : FindObjectOfType<InventorySystem>();
            if (balance == null) balance = GameManager.Instance != null ? GameManager.Instance.Balance : GameBalance.LoadOrDefault(null);
        }

        /// <summary>Giá hiện tại của 1 món (đã tính lạm phát).</summary>
        public int PriceOf(ShopEntry e)
        {
            if (e == null) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(e.basePrice * (1f + e.inflationPerPurchase * e.soldCount)));
        }

        /// <summary>Còn mua được không + lý do (UI hiển thị nút xám).</summary>
        public bool CanBuy(ShopEntry e, out string reason)
        {
            reason = null;
            if (e == null || e.item == null) { reason = "Món này không bán."; return false; }
            if (e.stockLimit >= 0 && e.soldCount >= e.stockLimit) { reason = "Đã hết hàng."; return false; }
            if (inventory == null) { reason = "Không có túi đồ."; return false; }

            var alchemy = GameManager.Instance != null ? GameManager.Instance.Alchemy : FindObjectOfType<AlchemySystem>();
            int level = alchemy != null ? alchemy.AlchemyLevel : 1;
            if (e.requiredAlchemyLevel > 0 && level < e.requiredAlchemyLevel)
            {
                reason = $"Cần Luyện Đan Sư cấp {e.requiredAlchemyLevel}.";
                return false;
            }

            int price = PriceOf(e);
            if (inventory.SpiritStones < price)
            {
                reason = $"Thiếu {price - inventory.SpiritStones} linh thạch.";
                return false;
            }
            return true;
        }

        /// <summary>Mua 1 món. Trả về true nếu thành công.</summary>
        public bool Buy(ShopEntry e)
        {
            if (!CanBuy(e, out string reason))
            {
                EventBus.RaiseToast(reason);
                return false;
            }

            int price = PriceOf(e);
            if (!inventory.SpendSpiritStones(price)) return false;

            inventory.AddItem(e.item.itemId, 1, silent: true);
            e.soldCount++;
            EventBus.RaiseToast($"Đã mua {e.item.displayName} với {price} linh thạch.");
            Changed?.Invoke();
            return true;
        }

        /// <summary>Giá bán lại (lấy từ ItemSO.sellPrice — designer đặt sẵn).</summary>
        public int SellPriceOf(ItemSO item) => item != null ? Mathf.Max(1, item.sellPrice) : 0;

        public bool Sell(ItemSO item, int count)
        {
            if (item == null || count <= 0 || inventory == null) return false;
            if (inventory.CountItem(item.itemId) < count) return false;
            inventory.RemoveItem(item.itemId, count);
            inventory.AddSpiritStones(SellPriceOf(item) * count);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Dùng cho SaveManager (lưu soldCount để không reset lạm phát khi load lại).</summary>
        public int[] CaptureSoldCounts()
        {
            var arr = new int[entries != null ? entries.Length : 0];
            for (int i = 0; i < arr.Length; i++) arr[i] = entries[i].soldCount;
            return arr;
        }

        public void RestoreSoldCounts(int[] arr)
        {
            if (arr == null || entries == null) return;
            for (int i = 0; i < entries.Length && i < arr.Length; i++) entries[i].soldCount = Mathf.Max(0, arr[i]);
        }
    }
}
