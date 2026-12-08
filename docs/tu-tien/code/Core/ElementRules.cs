using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Bảng tương sinh / tương khắc ngũ hành và các tiện ích tra cứu.
    /// Công thức đúng theo yêu cầu: khắc +25% sát thương, bị khắc −20%.
    /// </summary>
    public static class ElementRules
    {
        // Hệ sinh ra hệ kế tiếp: Kim → Thủy → Mộc → Hỏa → Thổ → Kim
        private static readonly SpiritElement[] SinhVong = { SpiritElement.None, SpiritElement.Thủy, SpiritElement.Hỏa, SpiritElement.Mộc, SpiritElement.Thổ, SpiritElement.Kim };

        // Hệ khắc: Kim→Mộc, Mộc→Thổ, Thổ→Thủy, Thủy→Hỏa, Hỏa→Kim
        private static readonly SpiritElement[] KhacVong = { SpiritElement.None, SpiritElement.Mộc, SpiritElement.Thổ, SpiritElement.Thủy, SpiritElement.Hỏa, SpiritElement.Kim };

        public const float BonusMultiplier = 1.25f;   // +25% khi khắc hệ
        public const float PenaltyMultiplier = 0.80f; // −20% khi bị khắc

        /// <summary>True nếu `attacker` khắc `defender` (chỉ đúng với 5 hệ cơ bản).</summary>
        public static bool IsCounterStrong(SpiritElement attacker, SpiritElement defender)
        {
            int a = (int)attacker, d = (int)defender;
            if (a < 1 || a > 5 || d < 1 || d > 5) return false; // biến dị không có bảng khắc
            return KhacVong[a] == defender;
        }

        /// <summary>True nếu `attacker` bị `defender` khắc.</summary>
        public static bool IsCounterWeak(SpiritElement attacker, SpiritElement defender)
            => IsCounterStrong(defender, attacker);

        /// <summary>Trả về hệ số sát thương cuối cùng (1.25 / 0.8 / 1.0).</summary>
        public static float ElementDamageMultiplier(SpiritElement atk, SpiritElement def)
        {
            if (IsCounterStrong(atk, def)) return BonusMultiplier;
            if (IsCounterWeak(atk, def)) return PenaltyMultiplier;
            return 1f;
        }

        /// <summary>Hệ được sinh ra khi hai hệ cùng tu luyện (dùng cho linh căn, hiển thị UI).</summary>
        public static SpiritElement IsSheng(SpiritElement a) =>
            ((int)a >= 1 && (int)a <= 5) ? SinhVong[(int)a] : SpiritElement.None;

        /// <summary>Màu UI cho từng hệ (dùng cho chữ bay, icon, viền linh căn).</summary>
        public static Color UiColor(SpiritElement e)
        {
            switch (e)
            {
                case SpiritElement.Kim: return new Color32(0xF2, 0xE1, 0x8F, 0xFF);  // vàng kim
                case SpiritElement.Mộc: return new Color32(0x6A, 0xC9, 0x5B, 0xFF);  // lục
                case SpiritElement.Thủy: return new Color32(0x54, 0xB4, 0xF0, 0xFF); // lam
                case SpiritElement.Hỏa: return new Color32(0xF2, 0x6B, 0x3F, 0xFF);  // đỏ cam
                case SpiritElement.Thổ: return new Color32(0xC8, 0x9B, 0x5E, 0xFF);  // nâu vàng
                case SpiritElement.Lôi: return new Color32(0xB9, 0x9C, 0xFF, 0xFF);
                case SpiritElement.Băng: return new Color32(0xA9, 0xE8, 0xF5, 0xFF);
                case SpiritElement.Phong: return new Color32(0xB8, 0xE9, 0xC7, 0xFF);
                case SpiritElement.Ám: return new Color32(0x8A, 0x6C, 0xC8, 0xFF);
                case SpiritElement.Quang: return new Color32(0xFF, 0xF3, 0xB0, 0xFF);
                default: return Color.white;
            }
        }

        /// <summary>Tên tiếng Việt có dấu để hiển thị.</summary>
        public static string DisplayName(SpiritElement e)
        {
            switch (e)
            {
                case SpiritElement.Kim: return "Kim";
                case SpiritElement.Mộc: return "Mộc";
                case SpiritElement.Thủy: return "Thủy";
                case SpiritElement.Hỏa: return "Hỏa";
                case SpiritElement.Thổ: return "Thổ";
                case SpiritElement.Lôi: return "Lôi";
                case SpiritElement.Băng: return "Băng";
                case SpiritElement.Phong: return "Phong";
                case SpiritElement.Ám: return "Ám";
                case SpiritElement.Quang: return "Quang";
                default: return "Vô hệ";
            }
        }
    }

    /// <summary>
    /// Màu theo phẩm chất vật phẩm (Phàm → Tiên). Gom ở một chỗ để túi đồ, tooltip, chữ rơi đều khớp.
    /// </summary>
    public static class QualityColors
    {
        public static readonly Color32[] Colors =
        {
            new Color32(0xD9, 0xD4, 0xC8, 0xFF), // Phàm phẩm – trắng ngà
            new Color32(0x7E, 0xD9, 0x57, 0xFF), // Linh phẩm – lục
            new Color32(0x4C, 0xC9, 0xF0, 0xFF), // Bảo phẩm  – lam
            new Color32(0xB3, 0x88, 0xFF, 0xFF), // Huyền phẩm – tím
            new Color32(0xF4, 0xA2, 0x61, 0xFF), // Địa phẩm  – cam
            new Color32(0xE7, 0x4C, 0x4C, 0xFF), // Thiên phẩm – đỏ
            new Color32(0xFF, 0xD9, 0x5A, 0xFF), // Tiên phẩm – vàng kim
        };

        public static Color Get(ItemQuality q) => Colors[Mathf.Clamp((int)q, 0, Colors.Length - 1)];
    }
}
