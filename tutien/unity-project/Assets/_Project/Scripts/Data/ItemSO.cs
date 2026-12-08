using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Một loại vật phẩm (đan dược, linh thảo, pháp bảo, bí tịch…).
    /// Tách "loại" (ScriptableObject, bất biến) khỏi "thể hiện trong túi" (ItemStack, struct có số lượng).
    /// Nhờ vậy túi 100 ô chỉ chiếm vài KB trong save.
    /// </summary>
    [CreateAssetMenu(fileName = "Item_", menuName = "Tu Tiên/Item", order = 3)]
    public class ItemSO : ScriptableObject
    {
        [Header("Nhận diện")]
        [Tooltip("ID duy nhất, KHÔNG đổi sau khi release (save dùng ID này). Ví dụ: pill_tu_khi_1")]
        public string itemId = "item_id";
        public string displayName = "Vật phẩm";
        [TextArea(2, 5)] public string description;
        public Sprite icon;                                 // 16×16 hoặc 24×24
        public ItemCategory category = ItemCategory.NguyenLieu;
        public ItemQuality quality = ItemQuality.PhamPham;

        [Header("Tồn kho")]
        [Min(1)] public int maxStack = 99;
        [Min(0)] public int buyPrice = 10;
        [Min(0)] public int sellPrice = 5;
        [Tooltip("Có được rơi từ quái / hái ngoài map không?")]
        public bool lootable = true;

        [Header("Đan dược – tác dụng khi dùng")]
        public ConsumableKind consumable = ConsumableKind.HealHealth;
        [Tooltip("Lượng hồi theo % máu/linh lực tối đa (0.35 = 35%).")]
        [Range(0f, 1f)] public float healPercent = 0.35f;
        [Tooltip("Lượng tu vi cộng thêm (nếu BoostCultivation).")]
        public float cultivationBoost = 0f;
        [Tooltip("Thời gian buff (giây). 0 = tức thời.")]
        public float durationSeconds = 0f;
        [Tooltip("Nếu là Phá Cảnh Đan: cộng thêm tỉ lệ đột phá (cộng dồn theo balancer).")]
        public float breakthroughBonus = 0.10f;

        [Header("Trang bị / pháp bảo")]
        [Tooltip("Modifiers gắn khi mặc. `stat` + `kind` + `value`.")]
        public List<EquipmentStat> equipmentStats = new List<EquipmentStat>();
        [Tooltip("Số phi kiếm cộng thêm khi trang bị pháp bảo này (kiếm trận).")]
        public int bonusFlyingSwords = 0;
        [Tooltip("Pháp bảo HỘ THÂN dùng trong lôi kiếp (giảm sát thương).")]
        public bool isGuardianTreasure = false;

        [Header("Bí tịch / công pháp")]
        [Tooltip("Nhân tố tu luyện khi trang bị công pháp này.")]
        public float manualCultivationMultiplier = 1f;
        [Tooltip("Hệ của thần thông chính (dùng cho ngũ hành tương khắc).")]
        public SpiritElement skillElement = SpiritElement.None;

        [Header("Dùng cho luyện đan (nếu là dược liệu)")]
        [Range(0f, 100f)] public float alchemyPotency = 10f;

        public bool IsStackable => maxStack > 1;
        public bool IsConsumable => category == ItemCategory.DanDuoc;
        public bool IsEquipment => category == ItemCategory.PhapBao || category == ItemCategory.BiTich;

        /// <summary>Hệ số chỉ số theo phẩm chất (dùng khi lắp trang bị hoặc so sánh).</summary>
        public static float QualityScale(ItemQuality q)
        {
            switch (q)
            {
                case ItemQuality.PhamPham: return 1.0f;
                case ItemQuality.LinhPham: return 1.6f;
                case ItemQuality.BaoPham: return 2.4f;
                case ItemQuality.HuyenPham: return 3.6f;
                case ItemQuality.DiaPham: return 5.2f;
                case ItemQuality.ThienPham: return 7.5f;
                default: return 10.0f; // Tiên phẩm
            }
        }

        /// <summary>
        /// Áp modifier của vật phẩm lên CharacterStats.
        /// `qualityOverride` cho phép áp theo phẩm của ô túi (đan/trang bị luyện ra), mặc định −1.
        /// </summary>
        public void ApplyTo(CharacterStats stats, int qualityOverride = -1)
        {
            if (stats == null || equipmentStats == null) return;
            ItemQuality q = qualityOverride >= 0 ? (ItemQuality)Mathf.Clamp(qualityOverride, 0, 6) : quality;
            float scale = QualityScale(q);
            for (int i = 0; i < equipmentStats.Count; i++)
            {
                EquipmentStat e = equipmentStats[i];
                float value = e.kind == ModifierKind.Flat ? e.value * scale : e.value; // % không nhân phẩm
                stats.AddModifier(new StatModifier(e.stat, e.kind, value, this));
            }
        }

        public void RemoveFrom(CharacterStats stats)
        {
            if (stats != null) stats.RemoveModifiersFrom(this);
        }
    }

    /// <summary>Một dòng chỉ số trên trang bị (serialize được trong Inspector).</summary>
    [Serializable]
    public struct EquipmentStat
    {
        public StatType stat;
        public ModifierKind kind;
        public float value;

        public EquipmentStat(StatType s, ModifierKind k, float v) { stat = s; kind = k; value = v; }
    }

    /// <summary>
    /// Một ô trong túi: itemId + số lượng + phẩm chất riêng của ô (struct nhỏ, serializable).
    ///
    /// Vì sao có `quality`? Đan luyện ra có phẩm khác nhau (Hạ/Trung/Thượng/Cực) trên CÙNG một
    /// ItemSO. Nếu chỉ lưu itemId thì đan Cực phẩm và Hạ phẩm sẽ gộp chung một ô và mất phẩm chất.
    /// Stack chỉ gộp khi trùng CẢ itemId VÀ quality.
    /// </summary>
    [Serializable]
    public struct ItemStack
    {
        public string itemId;
        public int count;
        [Tooltip("Phẩm chất của riêng ô này. -1 = dùng phẩm mặc định của ItemSO.")]
        public int quality;

        public ItemStack(string id, int n, int qualityOverride = -1)
        {
            itemId = id; count = n; quality = qualityOverride;
        }

        public bool IsEmpty => string.IsNullOrEmpty(itemId) || count <= 0;
        public static ItemStack Empty => new ItemStack(null, 0);
        public ItemQuality ResolveQuality(ItemSO def) =>
            quality >= 0 ? (ItemQuality)Mathf.Clamp(quality, 0, 6) : (def != null ? def.quality : ItemQuality.PhamPham);
    }
}
