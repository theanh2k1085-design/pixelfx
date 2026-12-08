using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// CÔNG PHÁP (tu luyện công pháp). Bản chất là ItemSO mở rộng, nhưng tách riêng
    /// để có thêm dữ liệu kỹ năng + hiệu ứng khi thi triển.
    ///
    /// Thiết kế: mỗi công pháp thuộc 1 hệ, có 1 kỹ năng chủ động (Q) + 1 bị động.
    /// Người chơi trang bị tối đa 3 công pháp: 1 chủ tu (multiplier lớn) + 2 phụ.
    /// </summary>
    [CreateAssetMenu(fileName = "Manual_", menuName = "Tu Tiên/Cultivation Manual", order = 4)]
    public class ManualSO : ScriptableObject
    {
        [Header("Nhận diện")]
        public string manualId = "manual_id";
        public string displayName = "Công pháp";
        [TextArea(3, 6)] public string description;
        public Sprite icon;
        public ItemQuality quality = ItemQuality.LinhPham;
        public SpiritElement element = SpiritElement.Kim;

        [Header("Tu luyện")]
        [Tooltip("Hệ số tốc độ tu luyện khi đây là công pháp CHỦ TU.")]
        [Range(0.5f, 5f)] public float cultivationMultiplier = 1.0f;

        [Tooltip("Hệ số tu luyện khi đây là công pháp PHỤ (thường thấp hơn).")]
        [Range(0f, 2f)] public float supportMultiplier = 0.25f;

        [Tooltip("Điểm Đạo Tâm khởi đầu (0..100) khi lĩnh ngộ công pháp này.")]
        [Range(0f, 100f)] public float baseDaoTam = 10f;

        [Header("Kỹ năng chủ động")]
        public string skillName = "Thần thông";
        [TextArea(2, 4)] public string skillDescription;
        [Tooltip("Hệ số nhân theo Công để tính sát thương: Damage = ATK × damageMultiplier.")]
        public float damageMultiplier = 1.8f;
        [Tooltip("Hồi chiêu (giây).")]
        public float cooldown = 4f;
        [Tooltip("Tiêu hao linh lực.")]
        public float spiritCost = 8f;
        [Tooltip("Số mục tiêu tối đa (1 = đơn thể, 0 = AOE quanh người).")]
        public int maxTargets = 3;
        [Tooltip("Bán kính ảnh hưởng (mét world).")]
        public float radius = 3f;
        [Tooltip("Hiệu ứng pixelfx đi kèm (Resources/Atlas) — xem UnityFxLoader.")]
        public string fxId = "FxLightningStrike";   // tên asset trong Resources/Atlas (cũng nhận id pixelfx)

        [Header("Bị động")]
        [Tooltip("Cộng % Công khi trang bị.")]
        [Range(0f, 1f)] public float passiveAttackPercent = 0f;
        [Tooltip("Cộng % Thủ khi trang bị.")]
        [Range(0f, 1f)] public float passiveDefensePercent = 0f;
        [Tooltip("Cộng % Máu khi trang bị.")]
        [Range(0f, 1f)] public float passiveHealthPercent = 0f;
        [Tooltip("Cộng % tốc chạy khi trang bị.")]
        [Range(0f, 1f)] public float passiveSpeedPercent = 0f;

        /// <summary>Áp passive lên stats (gọi khi trang bị). Source = asset này để gỡ theo nguồn.</summary>
        public void ApplyPassives(CharacterStats stats)
        {
            if (stats == null) return;
            if (passiveAttackPercent > 0f) stats.AddModifier(new StatModifier(StatType.Attack, ModifierKind.Percent, passiveAttackPercent, this));
            if (passiveDefensePercent > 0f) stats.AddModifier(new StatModifier(StatType.Defense, ModifierKind.Percent, passiveDefensePercent, this));
            if (passiveHealthPercent > 0f) stats.AddModifier(new StatModifier(StatType.MaxHealth, ModifierKind.Percent, passiveHealthPercent, this));
            if (passiveSpeedPercent > 0f) stats.AddModifier(new StatModifier(StatType.MoveSpeed, ModifierKind.Percent, passiveSpeedPercent, this));
        }

        public void RemovePassives(CharacterStats stats)
        {
            if (stats != null) stats.RemoveModifiersFrom(this);
        }
    }
}
