using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Bus sự kiện tĩnh, KIỂU MẠNH, KHÔNG DÙNG STRING.
    /// - Logic (CultivationManager, Combat…) phát sự kiện → UI chỉ lắng nghe, không reference ngược.
    /// - Mỗi sự kiện là struct ⇒ không cấp phát bộ nhớ khi phát.
    /// - Có thể Reset() để tránh rò rỉ subscriber khi chạy Play Mode nhiều lần trong Editor.
    /// </summary>
    public static class EventBus
    {
        // ----- Chỉ số / Tu vi -----
        public static event Action<StatSnapshot> StatsChanged;
        public static event Action<CultivationSnapshot> CultivationChanged;
        public static event Action<int, int> StageChanged;             // (stage cũ, stage mới)
        public static event Action<BreakthroughResult> BreakthroughResolved;

        // ----- Độ kiếp -----
        public static event Action<TribulationPhase> TribulationPhaseChanged;
        public static event Action<TribulationInfo> TribulationStarted;
        public static event Action<bool, string> TribulationEnded;     // (thành công, thông điệp)
        public static event Action<int> TribulationBoltStruck;         // số hiệu đạo sét (1-based)

        // ----- Chiến đấu -----
        public static event Action<DamageInfo> DamageDealt;            // để bắn số bay + hit flash
        public static event Action<EnemyKilledInfo> EnemyKilled;
        public static event Action<UnityEngine.Object> PlayerDied;
        public static event Action<string, float> PlayerDebuffChanged; // (tên debuff, thời gian còn lại)

        // ----- Vật phẩm / Luyện đan -----
        public static event Action<string, int> ItemAdded;             // (itemId, số lượng)
        public static event Action<string, int> ItemRemoved;
        public static event Action<AlchemyResult> AlchemyCompleted;
        public static event Action<int> SpiritStoneChanged;            // linh thạch hiện có

        // ----- Linh căn / Tiến trình -----
        public static event Action<SpiritRootSnapshot> SpiritRootAssigned;
        public static event Action<OfflineReport> OfflineReportReady;

        // ----- Nhiệm vụ (Quest) -----
        /// <summary>Nhận nhiệm vụ mới. Tham số: questId.</summary>
        public static event Action<string> QuestAccepted;
        /// <summary>Tiến độ nhiệm vụ đổi. Tham số: (questId, hoàn thành 0..1).</summary>
        public static event Action<string, float> QuestProgressChanged;
        /// <summary>Nhiệm vụ hoàn thành + đã cấp thưởng. Tham số: questId.</summary>
        public static event Action<string> QuestCompleted;
        /// <summary>Danh sách nhiệm vụ đang theo thay đổi (nhận/bỏ/xong) — UI dựng lại.</summary>
        public static event Action QuestListChanged;

        // ----- Tiện ích -----
        public static event Action<string> Toast;                      // thông báo ngắn
        public static event Action SaveCompleted;

        public static void RaiseStatsChanged(StatSnapshot s) => StatsChanged?.Invoke(s);
        public static void RaiseCultivationChanged(CultivationSnapshot s) => CultivationChanged?.Invoke(s);
        public static void RaiseStageChanged(int oldStage, int newStage) => StageChanged?.Invoke(oldStage, newStage);
        public static void RaiseBreakthroughResolved(BreakthroughResult r) => BreakthroughResolved?.Invoke(r);
        public static void RaiseTribulationPhaseChanged(TribulationPhase p) => TribulationPhaseChanged?.Invoke(p);
        public static void RaiseTribulationStarted(TribulationInfo i) => TribulationStarted?.Invoke(i);
        public static void RaiseTribulationEnded(bool ok, string msg) => TribulationEnded?.Invoke(ok, msg);
        public static void RaiseTribulationBoltStruck(int n) => TribulationBoltStruck?.Invoke(n);
        public static void RaiseDamageDealt(in DamageInfo d) => DamageDealt?.Invoke(d);
        public static void RaiseEnemyKilled(in EnemyKilledInfo e) => EnemyKilled?.Invoke(e);
        public static void RaisePlayerDied(UnityEngine.Object who) => PlayerDied?.Invoke(who);
        public static void RaisePlayerDebuffChanged(string id, float remain) => PlayerDebuffChanged?.Invoke(id, remain);
        public static void RaiseItemAdded(string id, int n) => ItemAdded?.Invoke(id, n);
        public static void RaiseItemRemoved(string id, int n) => ItemRemoved?.Invoke(id, n);
        public static void RaiseAlchemyCompleted(in AlchemyResult r) => AlchemyCompleted?.Invoke(r);
        public static void RaiseSpiritStoneChanged(int total) => SpiritStoneChanged?.Invoke(total);
        public static void RaiseSpiritRootAssigned(in SpiritRootSnapshot r) => SpiritRootAssigned?.Invoke(r);
        public static void RaiseOfflineReportReady(in OfflineReport r) => OfflineReportReady?.Invoke(r);
        // ----- Nhiệm vụ -----
        public static void RaiseQuestAccepted(string questId) => QuestAccepted?.Invoke(questId);
        public static void RaiseQuestProgressChanged(string questId, float completion01) => QuestProgressChanged?.Invoke(questId, completion01);
        public static void RaiseQuestCompleted(string questId) => QuestCompleted?.Invoke(questId);
        public static void RaiseQuestListChanged() => QuestListChanged?.Invoke();

        public static void RaiseToast(string msg) => Toast?.Invoke(msg);
        public static void RaiseSaveCompleted() => SaveCompleted?.Invoke();

        /// <summary>
        /// Gỡ TẤT CẢ subscriber. Gọi trong RuntimeInitializeOnLoadMethod để lần Enter Play
        /// subsequent không bị double-subscribe (bug kinh điển của static event trong Unity).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetAll()
        {
            StatsChanged = null;
            CultivationChanged = null;
            StageChanged = null;
            BreakthroughResolved = null;
            TribulationPhaseChanged = null;
            TribulationStarted = null;
            TribulationEnded = null;
            TribulationBoltStruck = null;
            DamageDealt = null;
            EnemyKilled = null;
            PlayerDied = null;
            PlayerDebuffChanged = null;
            ItemAdded = null;
            ItemRemoved = null;
            AlchemyCompleted = null;
            SpiritStoneChanged = null;
            SpiritRootAssigned = null;
            OfflineReportReady = null;
            QuestAccepted = null;
            QuestProgressChanged = null;
            QuestCompleted = null;
            QuestListChanged = null;
            Toast = null;
            SaveCompleted = null;
        }

        // Danh sách subscriber chỉ để debug; không dùng trong vòng lặp game.
        private static readonly List<string> _log = new List<string>(32);
        public static void LogEvent(string tag)
        {
            if (_log.Count >= 32) _log.RemoveAt(0);
            _log.Add(tag);
        }
    }

    /// <summary>Thông tin linh căn khi tái sinh / khởi tạo (struct để truyền qua bus).</summary>
    public struct SpiritRootSnapshot
    {
        public SpiritRootQuality Quality;
        public float Multiplier;          // hệ số tốc độ tu luyện
        public SpiritElement Primary;     // hệ chính (dùng cho sát thương ngũ hành)
        public SpiritElement Secondary;   // hệ phụ (None nếu đơn hệ)
        public SpiritElement Tertiary;    // hệ thứ ba (chỉ Tạp/Phế)
        public string DisplayName;        // "Kim – Mộc · Chân Linh Căn"
        public int Seed;                  // seed để tái tạo giống hệt khi load
    }
}
