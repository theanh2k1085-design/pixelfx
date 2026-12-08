using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// TOÀN BỘ CÔNG THỨC CÂN BẰNG CỦA HỆ THỐNG TU LUYỆN NẰM Ở ĐÂY.
    /// Tách khỏi gameplay để bạn có thể tinh chỉnh số liệu mà không phải mở file logic 800 dòng.
    ///
    /// BẢNG SỐ LIỆU CHUẨN (xem docs/05-so-lieu.md):
    ///   RequiredCultivation(stage) = 120 × 1.26^(stage−1)         (stage = 1..42)
    ///   StatScale(majorRealm)      = 1.55^(majorRealm)            (nhảy qua đại cảnh giới)
    ///   StatScale(minorStage)      = 1.18^(stageInRealm)          (mỗi bậc nhỏ)
    ///   BaseGainPerSecond(v)       = 1.0 × 1.14^(stage−1)         (nền, CHƯA nhân linh căn/công pháp)
    ///
    /// Vì Required (1.26) > Gain (1.14), mỗi bậc sau lâu hơn bậc trước 1.26/1.14 ≈ 10.5% —
    /// đây là "độ dốc" chuẩn của idle/MMO tu tiên: không bao giờ đứng yên, không quá nhanh.
    /// </summary>
    [CreateAssetMenu(fileName = "CultivationBalance", menuName = "Tu Tiên/Cultivation Balance", order = 1)]
    public class CultivationBalance : ScriptableObject
    {
        [Header("1. Tu vi yêu cầu")]
        [Tooltip("Tu vi cần ở bậc 1 (Phàm Nhân).")]
        public float baseCultivation = 120f;

        [Tooltip("Hệ số tăng giữa các bậc. 1.26 ⇒ bậc sau lâu hơn ~26%.")]
        [Range(1.05f, 1.60f)] public float cultivationGrowth = 1.26f;

        [Header("2. Tốc độ hấp thụ nền")]
        [Tooltip("Tu vi/giây ở bậc 1 khi ngồi thiền, linh căn x1, công pháp x1, môi trường x1.")]
        public float baseGainPerSecond = 1.0f;

        [Tooltip("Hệ số tăng tốc độ hấp thụ theo bậc. 1.14 ⇒ luôn CHẬM hơn growth 1.26.")]
        [Range(1.05f, 1.30f)] public float gainGrowth = 1.14f;

        [Header("3. Linh căn – nhân tố tu luyện")]
        [Tooltip("Phế linh căn (5 hệ tạp).")]
        public float rootPhep = 0.50f;
        [Tooltip("Tạp linh căn (3–4 hệ).")]
        public float rootTap = 0.80f;
        [Tooltip("Chân linh căn (2 hệ).")]
        public float rootChan = 1.20f;
        [Tooltip("Địa linh căn (đơn hệ).")]
        public float rootDia = 1.80f;
        [Tooltip("Thiên linh căn (đơn hệ thuần khiết).")]
        public float rootThien = 2.50f;
        [Tooltip("Hỗn Độn thể (biến dị đặc biệt).")]
        public float rootHonDon = 3.00f;

        [Header("4. Môi trường – mật độ linh khí")]
        public float densityNhieuMaKhi = 0.50f;
        public float densityThuong = 1.00f;
        public float densityLinhMach = 1.60f;
        public float densityTienThien = 2.50f;

        [Header("5. Nhân tố khác")]
        [Tooltip("Hệ số khi nhân vật ĐANG ngồi thiền (tĩnh tọa). Nếu đánh quái thì tu vi lấy 35%.")]
        public float meditateMultiplier = 1.00f;
        [Tooltip("Hệ số tu vi khi đang chiến đấu / di chuyển.")]
        public float activeCombatMultiplier = 0.35f;
        [Tooltip("Hệ số tu vi offline so với online (offline thường chậm hơn để khuyến khích chơi).")]
        public float offlineMultiplier = 0.60f;
        [Tooltip("Trần tích luỹ offline (giờ). 12h ⇒ người chơi phải quay lại mỗi ngày.")]
        public float offlineCapHours = 12f;

        [Header("6. Đột phá")]
        [Tooltip("Tỉ lệ cơ sở khi đột phá bậc nhỏ (không phải ải lớn).")]
        [Range(0.5f, 1f)] public float minorBreakthroughBaseRate = 1f;

        [Tooltip("Điểm Đạo Tâm cộng thêm tối đa vào tỉ lệ ải lớn (0.25 = +25%).")]
        [Range(0f, 0.5f)] public float daoTamBonus = 0.25f;

        [Tooltip("Đan Phá Cảnh cộng thêm bao nhiêu tỉ lệ (mỗi viên).")]
        public float breakthroughPillBonus = 0.10f;

        [Tooltip("Tối đa số viên Phá Cảnh được dùng cho một lần đột phá.")]
        public int breakthroughPillMax = 3;

        [Tooltip("Pháp bảo hộ thân: mỗi cái giảm bao nhiêu % tổng sát thương lôi kiếp.")]
        [Range(0f, 0.8f)] public float guardianTreasureReduction = 0.15f;

        [Tooltip("Trận pháp dẫn lôi giảm thêm bao nhiêu % (không cộng dồn vượt trần bên dưới).")]
        public float formationReduction = 0.20f;

        [Tooltip("Trần giảm sát thương lôi kiếp từ trang bị/trận pháp.")]
        [Range(0f, 0.8f)] public float tribulationReductionCap = 0.60f;

        [Header("7. Lôi kiếp – sát thương từng đạo")]
        [Tooltip("Đạo sét đầu tiên lấy bao nhiêu % máu tối đa của người chơi.")]
        public float firstBoltHealthFraction = 0.12f;

        [Tooltip("Mỗi đạo sau mạnh hơn đạo trước bao nhiêu (0.30 = +30%).")]
        public float boltGrowth = 0.30f;

        [Tooltip("Thời gian nghỉ giữa hai đạo sét (giây) — đủ để bấm pháp bảo/đan.")]
        public float boltInterval = 1.8f;

        [Tooltip("Thời gian kiếp vân tụ hội trước đạo sét đầu.")]
        public float cloudGatheringTime = 3.0f;

        [Header("8. Thất bại độ kiếp – Tẩu hoả nhập ma")]
        [Tooltip("Mất bao nhiêu % tu vi hiện tại khi thất bại.")]
        [Range(0f, 1f)] public float failureCultivationLoss = 0.50f;
        [Tooltip("Tụt bao nhiêu bậc khi thất bại (1 = mất 1 tiểu cảnh giới).")]
        public int failureStageDrop = 1;
        [Tooltip("Debuff Đạo Thương kéo dài bao nhiêu phút.")]
        public float daoThuongMinutes = 10f;
        [Tooltip("Đạo Thương giảm bao nhiêu % công/thủ.")]
        [Range(0f, 0.9f)] public float daoThuongPenalty = 0.30f;

        [Header("9. Tu luyện offline")]
        [Tooltip("Tu vi offline mỗi giây có bị tính theo tốc độ TĨNH TỌA không? (true = tốt cho người chơi).")]
        public bool offlineUsesMeditationRate = true;

        // ------------------------------------------------------------------
        //  CÔNG THỨC – TẤT CẢ LÀ HÀM THUẦN, DỄ UNIT TEST
        // ------------------------------------------------------------------

        /// <summary>Tu vi cần để rời bậc `globalStage` (1..42).</summary>
        public float RequiredCultivation(int globalStage)
            => baseCultivation * Mathf.Pow(cultivationGrowth, Mathf.Max(0, globalStage - 1));

        /// <summary>Tốc độ hấp thụ nền (chưa nhân bất kỳ hệ số nào).</summary>
        public float BaseGain(int globalStage)
            => baseGainPerSecond * Mathf.Pow(gainGrowth, Mathf.Max(0, globalStage - 1));

        /// <summary>Hệ số linh căn theo phẩm chất.</summary>
        public float RootMultiplier(SpiritRootQuality q)
        {
            switch (q)
            {
                case SpiritRootQuality.PhepLinhCan: return rootPhep;
                case SpiritRootQuality.TapLinhCan: return rootTap;
                case SpiritRootQuality.ChanLinhCan: return rootChan;
                case SpiritRootQuality.DiaLinhCan: return rootDia;
                case SpiritRootQuality.ThienLinhCan: return rootThien;
                default: return rootHonDon;
            }
        }

        /// <summary>Hệ số mật độ linh khí môi trường.</summary>
        public float DensityMultiplier(SpiritDensity d)
        {
            switch (d)
            {
                case SpiritDensity.NhieuMaKhi: return densityNhieuMaKhi;
                case SpiritDensity.LinhMach: return densityLinhMach;
                case SpiritDensity.TienThien: return densityTienThien;
                default: return densityThuong;
            }
        }

        /// <summary>
        /// Tốc độ tu vi/giây cuối cùng:
        /// Gain = Base(stage) × Root × Manual × Density × StateMultiplier × OtherBonuses
        /// </summary>
        public float ComputeGainPerSecond(int globalStage, float rootMultiplier, float manualMultiplier,
                                          SpiritDensity density, bool meditating, float otherBonusMultiplier = 1f)
        {
            float state = meditating ? meditateMultiplier : activeCombatMultiplier;
            float gain = BaseGain(globalStage) * Mathf.Max(0.01f, rootMultiplier) * Mathf.Max(0.01f, manualMultiplier)
                         * DensityMultiplier(density) * state * Mathf.Max(0.01f, otherBonusMultiplier);
            return gain;
        }

        /// <summary>
        /// Tổng % máu mà cả chuỗi lôi kiếp sẽ lấy (trước khi trừ giáp/kháng).
        /// Với 9 đạo, growth 1.3, first 0.12 ⇒ tổng ≈ 384% máu ⇒ buộc phải có pháp bảo/đan.
        /// </summary>
        public float TotalBoltFraction(int bolts)
        {
            float sum = 0f, f = firstBoltHealthFraction;
            for (int i = 0; i < bolts; i++)
            {
                sum += f;
                f *= (1f + boltGrowth);
            }
            return sum;
        }

        /// <summary>% máu của đạo sét thứ i (0-based).</summary>
        public float BoltFraction(int boltIndex)
            => firstBoltHealthFraction * Mathf.Pow(1f + boltGrowth, boltIndex);

        /// <summary>
        /// Tỉ lệ thành công đột phá ải lớn:
        /// P = BaseRealm × (1 + DaoTam) + PillBonus × pills, kẹp [0.05, 0.95].
        /// Không bao giờ 100%: tu tiên phải có rủi ro.
        /// </summary>
        public float BreakthroughChance(float realmBaseRate, float daoTam01, int pills)
        {
            int used = Mathf.Clamp(pills, 0, breakthroughPillMax);
            float p = realmBaseRate * (1f + daoTamBonus * Mathf.Clamp01(daoTam01)) + breakthroughPillBonus * used;
            return Mathf.Clamp(p, 0.05f, 0.95f);
        }

        /// <summary>Tổng giảm sát thương lôi kiếp (đã kẹp trần).</summary>
        public float TribulationReduction(int guardianTreasures, bool formationActive)
        {
            float r = guardianTreasures * guardianTreasureReduction + (formationActive ? formationReduction : 0f);
            return Mathf.Clamp(r, 0f, tribulationReductionCap);
        }

        /// <summary>Tu vi nhận được khi offline (đã cắt trần), gọi mỗi lần mở game.</summary>
        public float ComputeOfflineGain(int globalStage, float rootMultiplier, float manualMultiplier,
                                        SpiritDensity density, double offlineSeconds, out long countedSeconds, out bool capped)
        {
            long capSeconds = (long)(offlineCapHours * 3600f);
            long actual = (long)System.Math.Max(0, offlineSeconds);
            countedSeconds = System.Math.Min(actual, capSeconds);
            capped = actual > capSeconds;

            float gainPerSecond = ComputeGainPerSecond(globalStage, rootMultiplier, manualMultiplier, density,
                                                       offlineUsesMeditationRate) * offlineMultiplier;
            return gainPerSecond * countedSeconds;
        }

        /// <summary>
        /// Số liệu tham khảo cho tài liệu: thời gian (phút) để xong một bậc ở tốc độ nền.
        /// </summary>
        public float BaselineMinutesForStage(int globalStage)
        {
            float gain = BaseGain(globalStage);
            return gain <= 0f ? 0f : RequiredCultivation(globalStage) / gain / 60f;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Cảnh báo nếu gainGrowth ≥ cultivationGrowth: game sẽ "tăng tốc vô hạn" và mất cân bằng.
            if (gainGrowth >= cultivationGrowth)
                Debug.LogWarning($"[CultivationBalance] gainGrowth ({gainGrowth}) ≥ cultivationGrowth ({cultivationGrowth}). " +
                                 "Thời gian mỗi bậc sẽ KHÔNG tăng dần — kiểm tra lại thiết kế.");
        }
#endif
    }
}
