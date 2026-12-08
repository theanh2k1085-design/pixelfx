using System;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Khuôn mẫu một "kiểu linh căn" (asset mẫu) + toàn bộ logic BỐC NGẪU NHIÊN linh căn.
    /// Bạn có thể tạo 5–10 asset mẫu (Kim – Đơn hệ, Thủy – Mộc song hệ…) hoặc random hoàn toàn.
    /// </summary>
    [CreateAssetMenu(fileName = "SpiritRoot_", menuName = "Tu Tiên/Spirit Root", order = 2)]
    public class SpiritRootSO : ScriptableObject
    {
        [Header("Định nghĩa")]
        public SpiritRootQuality quality = SpiritRootQuality.TapLinhCan;
        public SpiritElement primaryElement = SpiritElement.Kim;
        public SpiritElement secondaryElement = SpiritElement.None;
        public SpiritElement tertiaryElement = SpiritElement.None;

        [Tooltip("Tên hiển thị: 'Kim – Mộc · Chân Linh Căn'. Để trống sẽ tự sinh.")]
        public string customDisplayName;

        [Tooltip("Tỉ lệ xuất hiện khi bốc ngẫu nhiên (trọng số). Càng hiếm càng nhỏ.")]
        [Min(0f)] public float dropWeight = 1f;

        [Tooltip("Mô tả fluff hiển thị ở màn tái sinh.")]
        [TextArea(2, 4)] public string flavorText;

        /// <summary>Bản chụp struct để đưa vào save + EventBus.</summary>
        public SpiritRootSnapshot ToSnapshot(int seed)
        {
            var balance = GameBalance.Instance;
            float mult = balance != null
                ? balance.cultivation.RootMultiplier(quality)
                : DefaultMultiplier(quality);

            string name = string.IsNullOrEmpty(customDisplayName)
                ? BuildDisplayName(primaryElement, secondaryElement, tertiaryElement, quality)
                : customDisplayName;

            return new SpiritRootSnapshot
            {
                Quality = quality,
                Multiplier = mult,
                Primary = primaryElement,
                Secondary = secondaryElement,
                Tertiary = tertiaryElement,
                DisplayName = name,
                Seed = seed,
            };
        }

        public static string BuildDisplayName(SpiritElement a, SpiritElement b, SpiritElement c, SpiritRootQuality q)
        {
            string elements = ElementRules.DisplayName(a);
            if (b != SpiritElement.None) elements += " – " + ElementRules.DisplayName(b);
            if (c != SpiritElement.None) elements += " – " + ElementRules.DisplayName(c);
            return elements + " · " + QualityName(q);
        }

        public static string QualityName(SpiritRootQuality q)
        {
            switch (q)
            {
                case SpiritRootQuality.PhepLinhCan: return "Phế Linh Căn";
                case SpiritRootQuality.TapLinhCan: return "Tạp Linh Căn";
                case SpiritRootQuality.ChanLinhCan: return "Chân Linh Căn";
                case SpiritRootQuality.DiaLinhCan: return "Địa Linh Căn";
                default: return "Thiên Linh Căn";
            }
        }

        public static float DefaultMultiplier(SpiritRootQuality q)
        {
            switch (q)
            {
                case SpiritRootQuality.PhepLinhCan: return 0.50f;
                case SpiritRootQuality.TapLinhCan: return 0.80f;
                case SpiritRootQuality.ChanLinhCan: return 1.20f;
                case SpiritRootQuality.DiaLinhCan: return 1.80f;
                default: return 2.50f;
            }
        }

        // ------------------------------------------------------------------
        //  BỐC NGẪU NHIÊN (deterministic theo seed ⇒ tái tạo giống hệt từ save)
        // ------------------------------------------------------------------

        /// <summary>
        /// Bốc một linh căn từ seed. Bảng tỉ lệ mục tiêu:
        ///   Phế 12% · Tạp 30% · Chân 33% · Địa 20% · Thiên 5%  (tổng 100)
        /// Thiên linh căn chỉ 5% ⇒ đúng chất "vạn người có một". Có thể thêm Hỗn Độn 0.5% ở bản mở rộng.
        /// </summary>
        public static SpiritRootSnapshot Roll(int seed)
        {
            var rng = new System.Random(seed);

            // 1. Chọn phẩm chất theo trọng số.
            double roll = rng.NextDouble() * 100.0;
            SpiritRootQuality quality;
            if (roll < 12.0) quality = SpiritRootQuality.PhepLinhCan;
            else if (roll < 42.0) quality = SpiritRootQuality.TapLinhCan;
            else if (roll < 75.0) quality = SpiritRootQuality.ChanLinhCan;
            else if (roll < 95.0) quality = SpiritRootQuality.DiaLinhCan;
            else quality = SpiritRootQuality.ThienLinhCan;

            // 2. Số hệ theo phẩm chất.
            int elementCount;
            switch (quality)
            {
                case SpiritRootQuality.PhepLinhCan: elementCount = 5; break;
                case SpiritRootQuality.TapLinhCan: elementCount = 3 + rng.Next(2); break;  // 3 hoặc 4
                case SpiritRootQuality.ChanLinhCan: elementCount = 2; break;
                default: elementCount = 1; break;
            }

            // 3. Bốc hệ không trùng trong 5 hệ cơ bản (+ biến dị rất hiếm cho Thiên linh căn).
            SpiritElement[] pool = { SpiritElement.Kim, SpiritElement.Mộc, SpiritElement.Thủy, SpiritElement.Hỏa, SpiritElement.Thổ };
            for (int i = pool.Length - 1; i > 0; i--) // Fisher–Yates với System.Random để deterministic
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            SpiritElement a = pool[0];
            SpiritElement b = elementCount >= 2 ? pool[1] : SpiritElement.None;
            SpiritElement c = elementCount >= 3 ? pool[2] : SpiritElement.None;

            // 3%. biến dị: Thiên linh căn đơn hệ có 30% thành biến dị (Lôi/Băng/Phong/Ám/Quang)
            if (quality == SpiritRootQuality.ThienLinhCan && rng.NextDouble() < 0.30)
            {
                SpiritElement[] mutated = { SpiritElement.Lôi, SpiritElement.Băng, SpiritElement.Phong, SpiritElement.Ám, SpiritElement.Quang };
                a = mutated[rng.Next(mutated.Length)];
            }

            string name = BuildDisplayName(a, b, c, quality);
            float mult = DefaultMultiplier(quality);
            // Thiên linh căn biến dị mạnh hơn một chút (x3.0) — thưởng cho may mắn cực hiếm.
            if (quality == SpiritRootQuality.ThienLinhCan && (int)a >= 6) mult = 3.0f;

            return new SpiritRootSnapshot
            {
                Quality = quality,
                Multiplier = mult,
                Primary = a, Secondary = b, Tertiary = c,
                DisplayName = name,
                Seed = seed,
            };
        }

        /// <summary>
        /// Suy ra linh căn từ một CẢNH GIỚI cụ thể… dùng cho NPC / quái (không cần save seed).
        /// </summary>
        public static SpiritRootSnapshot RollForLevel(int enemyLevel, int seed)
        {
            var r = Roll(seed ^ (enemyLevel * 7919));
            // Quái yếu không bao giờ có linh căn Thiên phẩm, tránh người chơi farm "núi vàng".
            if (enemyLevel < 10 && r.Quality >= SpiritRootQuality.DiaLinhCan)
                r.Quality = SpiritRootQuality.ChanLinhCan;
            return r;
        }
    }
}
