using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// QUẢN LÝ NHIỆM VỤ — theo dõi tiến độ, nhận/trả, cấp thưởng, lưu vào save.
    ///
    /// LUỒNG DỮ LIỆU:
    ///   EventBus.EnemyKilled ─┐
    ///   EventBus.ItemAdded  ──┤
    ///   EventBus.StageChanged ┼──► QuestManager.OnXxx()  ──► AdvanceObjective()
    ///   EventBus.AlchemyCompleted ─┘                            │
    ///                                                           ▼
    ///                                            EventBus.QuestProgressChanged
    ///                                                           │
    ///                                       QuestPanelUI / QuestTrackerUI cập nhật
    ///
    /// TẠI SAO TIẾN ĐỘ LƯU THEO (questId, objectiveIndex):
    ///   Nếu lưu theo thứ tự mảng thì khi ai đó chèn 1 mục tiêu vào giữa asset, save cũ
    ///   sẽ map sai. Dùng khoá ghép chuỗi + chỉ số mục tiêu nên chèn/xoá vẫn an toàn.
    ///
    /// TỐI ƯU:
    ///   - Không LINQ, không LINQ-to-objects trong Update.
    ///   - Dictionary tra cứu O(1) cho questId; danh sách active chỉ vài phần tử.
    ///   - Không Instantiate/Destroy; event do hệ thống khác lo.
    /// </summary>
    [DefaultExecutionOrder(-50)]   // chạy trước UI để OnEnable của UI kịp đăng ký
    public class QuestManager : MonoBehaviour
    {
        public static QuestManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSingleton() => Instance = null;

        [Header("Dữ liệu")]
        [Tooltip("Toàn bộ QuestSO của game. Có thể để trống và gán trong GameBalance nếu bạn mở rộng.")]
        [SerializeField] private QuestSO[] allQuests = new QuestSO[0];

        [Tooltip("Tự nhận các nhiệm vụ có autoAccept khi đủ điều kiện.")]
        [SerializeField] private bool autoAcceptEnabled = true;

        [Tooltip("Tự nhận nhiệm vụ Tân Thủ đầu tiên khi vào game lần đầu.")]
        [SerializeField] private bool autoStartFirstQuest = true;

        [Header("Tham chiếu (tự tìm nếu để trống)")]
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private CultivationManager cultivation;

        // ------------------------------------------------------------------
        //  TRẠNG THÁI TIẾN ĐỘ (struct — không cấp phát khi đọc)
        // ------------------------------------------------------------------

        [Serializable]
        public struct ObjectiveProgress
        {
            public string questId;
            public int objectiveIndex;
            public int current;

            public ObjectiveProgress(string q, int idx, int cur)
            {
                questId = q; objectiveIndex = idx; current = cur;
            }
        }

        // questId -> index trong allQuests (tra O(1))
        private readonly Dictionary<string, QuestSO> _byId = new Dictionary<string, QuestSO>(32);
        // questId -> tiến độ từng mục tiêu
        private readonly Dictionary<string, int[]> _progress = new Dictionary<string, int[]>(16);
        private readonly List<string> _active = new List<string>(8);      // đang theo
        private readonly List<string> _completed = new List<string>(32);   // đã xong

        private const int MaxActiveQuests = 6;

        /// <summary>Danh sách nhiệm vụ đang theo (chỉ đọc).</summary>
        public IReadOnlyList<string> ActiveQuestIds => _active;

        /// <summary>Số nhiệm vụ đã hoàn thành — dùng cho thống kê / thành tựu.</summary>
        public int CompletedCount => _completed.Count;

        // ------------------------------------------------------------------
        //  VÒNG ĐỜI
        // ------------------------------------------------------------------

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;

            BuildIndex();

            if (inventory == null) inventory = FindObjectOfType<InventorySystem>();
            if (cultivation == null) cultivation = FindObjectOfType<CultivationManager>();
        }

        private void OnEnable()
        {
            EventBus.EnemyKilled += OnEnemyKilled;
            EventBus.ItemAdded += OnItemAdded;
            EventBus.StageChanged += OnStageChanged;
            EventBus.AlchemyCompleted += OnAlchemyCompleted;
            EventBus.BreakthroughResolved += OnBreakthroughResolved;
        }

        private void OnDisable()
        {
            EventBus.EnemyKilled -= OnEnemyKilled;
            EventBus.ItemAdded -= OnItemAdded;
            EventBus.StageChanged -= OnStageChanged;
            EventBus.AlchemyCompleted -= OnAlchemyCompleted;
            EventBus.BreakthroughResolved -= OnBreakthroughResolved;
        }

        /// <summary>Gọi SAU khi SaveManager.LoadGame() nạp xong tiến độ.</summary>
        public void InitializeFromSave()
        {
            BuildIndex();

            if (autoStartFirstQuest && _active.Count == 0 && _completed.Count == 0)
            {
                QuestSO first = FindFirstAvailable();
                if (first != null) AcceptQuest(first, silent: true);
            }

            if (autoAcceptEnabled) EvaluateAutoAccept();
        }

        private void BuildIndex()
        {
            _byId.Clear();

            // Nếu Inspector chưa gán, lấy từ GameBalance.quests (nguồn duy nhất cho toàn bộ dữ liệu).
            if (allQuests == null || allQuests.Length == 0)
            {
                GameBalance balance = GameManager.Instance != null ? GameManager.Instance.Balance
                    : GameBalance.LoadOrDefault(null);
                if (balance != null && balance.quests != null) allQuests = balance.quests;
            }

            if (allQuests == null) return;

            for (int i = 0; i < allQuests.Length; i++)
            {
                QuestSO q = allQuests[i];
                if (q == null || string.IsNullOrEmpty(q.questId)) continue;
                if (_byId.ContainsKey(q.questId))
                {
                    Debug.LogWarning($"[QuestManager] Trùng questId '{q.questId}' — bỏ qua asset {q.name}.");
                    continue;
                }
                _byId.Add(q.questId, q);
            }
        }

        // ------------------------------------------------------------------
        //  TRUY VẤN
        // ------------------------------------------------------------------

        public QuestSO GetQuest(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return null;
            return _byId.TryGetValue(questId, out QuestSO q) ? q : null;
        }

        public bool IsActive(string questId) => _active.Contains(questId);
        public bool IsCompleted(string questId) => _completed.Contains(questId);

        /// <summary>Tiến độ hiện tại của 1 mục tiêu (0 nếu chưa theo).</summary>
        public int GetProgress(string questId, int objectiveIndex)
        {
            if (!_progress.TryGetValue(questId, out int[] arr) || arr == null) return 0;
            if (objectiveIndex < 0 || objectiveIndex >= arr.Length) return 0;
            return arr[objectiveIndex];
        }

        /// <summary>Kiểm tra điều kiện mở khoá (bậc cảnh giới + prerequisite).</summary>
        public bool IsUnlocked(QuestSO quest)
        {
            if (quest == null) return false;
            if (IsCompleted(quest.questId)) return false;

            if (quest.prerequisite != null && !IsCompleted(quest.prerequisite.questId))
                return false;

            int stage = cultivation != null ? cultivation.GlobalStage : 1;
            return stage >= Mathf.Max(1, quest.requiredGlobalStage);
        }

        /// <summary>Nhiệm vụ Tân Thủ đầu tiên đang mở và chưa nhận — dùng cho autoStart.</summary>
        private QuestSO FindFirstAvailable()
        {
            QuestSO best = null;
            for (int i = 0; i < allQuests.Length; i++)
            {
                QuestSO q = allQuests[i];
                if (q == null || q.category != QuestCategory.TanThu) continue;
                if (!IsUnlocked(q)) continue;
                // Ưu tiên nhiệm vụ không có prerequisite (đầu chuỗi).
                if (q.prerequisite == null) return q;
                if (best == null) best = q;
            }
            return best;
        }

        /// <summary>% tiến độ tổng của 1 nhiệm vụ (0..1) — dùng cho thanh progress HUD.</summary>
        public float GetCompletion01(QuestSO quest)
        {
            if (quest == null || quest.objectives == null || quest.objectives.Length == 0) return 0f;

            int done = 0, total = 0;
            for (int i = 0; i < quest.objectives.Length; i++)
            {
                QuestObjective o = quest.objectives[i];
                if (o == null) continue;
                int need = Mathf.Max(1, o.requiredCount);
                total += need;
                done += Mathf.Clamp(GetProgress(quest.questId, i), 0, need);
            }
            return total > 0 ? (float)done / total : 0f;
        }

        // ------------------------------------------------------------------
        //  NHẬN / HUỶ
        // ------------------------------------------------------------------

        /// <summary>Nhận nhiệm vụ (gọi từ UI hoặc NPC). Trả false nếu không hợp lệ.</summary>
        public bool AcceptQuest(QuestSO quest, bool silent = false)
        {
            if (quest == null) return false;
            if (IsActive(quest.questId) || IsCompleted(quest.questId)) return false;
            if (!IsUnlocked(quest))
            {
                if (!silent) EventBus.RaiseToast("Chưa đủ điều kiện nhận nhiệm vụ này.");
                return false;
            }
            if (_active.Count >= MaxActiveQuests)
            {
                if (!silent) EventBus.RaiseToast($"Chỉ theo tối đa {MaxActiveQuests} nhiệm vụ cùng lúc.");
                return false;
            }

            _active.Add(quest.questId);

            // Khởi tạo mảng tiến độ đúng độ dài mục tiêu.
            int count = quest.objectives != null ? quest.objectives.Length : 0;
            if (!_progress.TryGetValue(quest.questId, out int[] arr) || arr == null || arr.Length != count)
                _progress[quest.questId] = arr = new int[count];

            // Nếu nhiệm vụ đã có sẵn điều kiện thoả (ví dụ ReachStage mà người chơi đã vượt),
            // đánh giá ngay để không bắt người chơi chờ event tiếp theo.
            EvaluateInstantObjectives(quest, arr);

            if (!silent)
            {
                EventBus.RaiseToast($"Nhận nhiệm vụ: {quest.displayName}");
                EventBus.RaiseQuestAccepted(quest.questId);
            }

            EventBus.RaiseQuestListChanged();
            CheckCompletion(quest);
            return true;
        }

        /// <summary>
        /// Với mục tiêu dạng "đạt bậc X" / "sở hữu N vật phẩm", trạng thái hiện tại đã thoả
        /// ngay lúc nhận. Không xử lý thì người chơi phải chờ một event *mới* mới được tính.
        /// </summary>
        private void EvaluateInstantObjectives(QuestSO quest, int[] arr)
        {
            if (quest.objectives == null) return;

            for (int i = 0; i < quest.objectives.Length && i < arr.Length; i++)
            {
                QuestObjective o = quest.objectives[i];
                if (o == null) continue;

                if (o.type == QuestObjectiveType.ReachStage)
                {
                    int stage = cultivation != null ? cultivation.GlobalStage : 1;
                    int target = Mathf.Max(1, o.requiredGlobalStage);
                    arr[i] = Mathf.Clamp(stage >= target ? o.requiredCount : 0, 0, o.requiredCount);
                }
                else if (o.type == QuestObjectiveType.CollectItem && inventory != null
                         && !string.IsNullOrEmpty(o.targetId))
                {
                    int held = inventory.CountItem(o.targetId);
                    arr[i] = Mathf.Clamp(held, 0, o.requiredCount);
                }
            }
        }

        /// <summary>Huỷ theo dõi (giữ tiến độ để nhận lại sau).</summary>
        public bool AbandonQuest(string questId)
        {
            if (!_active.Remove(questId)) return false;
            EventBus.RaiseToast("Đã bỏ theo dõi nhiệm vụ.");
            EventBus.RaiseQuestListChanged();
            return true;
        }

        // ------------------------------------------------------------------
        //  XỬ LÝ EVENT
        // ------------------------------------------------------------------

        private void OnEnemyKilled(EnemyKilledInfo info)
        {
            AdvanceMatching(QuestObjectiveType.KillEnemy, info.EnemyId, 1);
        }

        private void OnItemAdded(string itemId, int count)
        {
            if (count <= 0) return;
            AdvanceMatching(QuestObjectiveType.CollectItem, itemId, count);
        }

        private void OnStageChanged(int oldStage, int newStage)
        {
            // Mục tiêu ReachStage KHÔNG cộng dồn — nó nhảy thẳng tới requiredCount khi đạt bậc.
            for (int a = 0; a < _active.Count; a++)
            {
                QuestSO quest = GetQuest(_active[a]);
                if (quest == null || quest.objectives == null) continue;

                int[] arr = _progress[quest.questId];
                bool changed = false;

                for (int i = 0; i < quest.objectives.Length && i < arr.Length; i++)
                {
                    QuestObjective o = quest.objectives[i];
                    if (o == null || o.type != QuestObjectiveType.ReachStage) continue;
                    if (newStage < Mathf.Max(1, o.requiredGlobalStage)) continue;
                    if (arr[i] >= o.requiredCount) continue;

                    arr[i] = o.requiredCount;
                    changed = true;
                }

                if (changed)
                {
                    RaiseProgress(quest);
                    CheckCompletion(quest);
                }
            }
        }

        private void OnAlchemyCompleted(AlchemyResult result)
        {
            if (!result.Success) return;
            AdvanceMatching(QuestObjectiveType.BrewPill, result.OutputItemId, 1);
        }

        private void OnBreakthroughResolved(BreakthroughResult result)
        {
            if (!result.Success) return;
            AdvanceMatching(QuestObjectiveType.Breakthrough, string.Empty, 1);
        }

        /// <summary>Cộng giây tĩnh tọa (gọi mỗi giây từ Update, không phải mỗi frame).</summary>
        public void ReportMeditationSecond()
        {
            AdvanceMatching(QuestObjectiveType.MeditateSeconds, string.Empty, 1);
        }

        /// <summary>Cộng dồn cho mọi mục tiêu khớp (type + targetId) của các nhiệm vụ đang theo.</summary>
        private void AdvanceMatching(QuestObjectiveType type, string targetId, int amount)
        {
            if (amount <= 0) return;

            for (int a = 0; a < _active.Count; a++)
            {
                QuestSO quest = GetQuest(_active[a]);
                if (quest == null || quest.objectives == null) continue;
                if (!_progress.TryGetValue(quest.questId, out int[] arr) || arr == null) continue;

                bool changed = false;

                for (int i = 0; i < quest.objectives.Length && i < arr.Length; i++)
                {
                    QuestObjective o = quest.objectives[i];
                    if (o == null || o.type != type) continue;

                    // targetId rỗng trong mục tiêu = đếm mọi thứ.
                    if (!string.IsNullOrEmpty(o.targetId) &&
                        !string.Equals(o.targetId, targetId, StringComparison.Ordinal))
                        continue;

                    int need = Mathf.Max(1, o.requiredCount);
                    if (arr[i] >= need) continue;

                    arr[i] = Mathf.Min(need, arr[i] + amount);
                    changed = true;
                }

                if (!changed) continue;

                RaiseProgress(quest);
                CheckCompletion(quest);
            }
        }

        private void RaiseProgress(QuestSO quest)
        {
            EventBus.RaiseQuestProgressChanged(quest.questId, GetCompletion01(quest));
        }

        // ------------------------------------------------------------------
        //  HOÀN THÀNH + THƯỞNG
        // ------------------------------------------------------------------

        private void CheckCompletion(QuestSO quest)
        {
            if (quest == null || quest.objectives == null) return;
            if (!_progress.TryGetValue(quest.questId, out int[] arr) || arr == null) return;

            for (int i = 0; i < quest.objectives.Length; i++)
            {
                QuestObjective o = quest.objectives[i];
                if (o == null) continue;
                int need = Mathf.Max(1, o.requiredCount);
                int cur = i < arr.Length ? arr[i] : 0;
                if (cur < need) return;   // còn mục tiêu chưa xong
            }

            CompleteQuest(quest);
        }

        private void CompleteQuest(QuestSO quest)
        {
            if (IsCompleted(quest.questId)) return;

            _active.Remove(quest.questId);
            if (!_completed.Contains(quest.questId)) _completed.Add(quest.questId);

            GrantReward(quest);

            EventBus.RaiseToast($"Hoàn thành: {quest.displayName}");
            EventBus.RaiseQuestCompleted(quest.questId);
            EventBus.RaiseQuestListChanged();

            // Mở khoá nhiệm vụ kế tiếp trong chuỗi.
            if (quest.nextQuest != null)
                AcceptQuest(quest.nextQuest, silent: true);

            if (autoAcceptEnabled) EvaluateAutoAccept();
        }

        private void GrantReward(QuestSO quest)
        {
            QuestReward r = quest.reward;
            if (r == null) return;

            if (r.spiritStones > 0 && inventory != null)
                inventory.AddSpiritStones(r.spiritStones);

            if (r.cultivationExp > 0 && cultivation != null)
                cultivation.AddCultivation(r.cultivationExp);

            if (r.itemIds != null && inventory != null)
            {
                for (int i = 0; i < r.itemIds.Length; i++)
                {
                    if (string.IsNullOrEmpty(r.itemIds[i])) continue;
                    int count = (r.itemCounts != null && i < r.itemCounts.Length) ? r.itemCounts[i] : 1;
                    if (count > 0) inventory.AddItem(r.itemIds[i], count, silent: true, quality: r.itemQuality);
                }
            }
        }

        /// <summary>Tự nhận mọi nhiệm vụ autoAccept đang mở. Chạy khi: nhận nhiệm vụ, hoàn thành, đột phá.</summary>
        private void EvaluateAutoAccept()
        {
            for (int i = 0; i < allQuests.Length; i++)
            {
                QuestSO q = allQuests[i];
                if (q == null || !q.autoAccept) continue;
                if (IsActive(q.questId) || IsCompleted(q.questId)) continue;
                if (!IsUnlocked(q)) continue;
                AcceptQuest(q, silent: true);
            }
        }

        // ------------------------------------------------------------------
        //  LƯU / NẠP
        // ------------------------------------------------------------------

        /// <summary>Chụp tiến độ để SaveManager ghi xuống đĩa.</summary>
        public QuestSaveState Capture()
        {
            var state = new QuestSaveState();
            state.activeQuestIds = _active.ToArray();
            state.completedQuestIds = _completed.ToArray();

            var list = new List<ObjectiveProgress>(16);
            foreach (KeyValuePair<string, int[]> kv in _progress)
            {
                int[] arr = kv.Value;
                if (arr == null) continue;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] <= 0) continue;
                    list.Add(new ObjectiveProgress(kv.Key, i, arr[i]));
                }
            }
            state.objectives = list.ToArray();
            return state;
        }

        /// <summary>Khôi phục tiến độ. Gọi trước InitializeFromSave().</summary>
        public void Restore(QuestSaveState state)
        {
            _active.Clear();
            _completed.Clear();
            _progress.Clear();
            if (state == null) return;

            if (state.completedQuestIds != null)
                for (int i = 0; i < state.completedQuestIds.Length; i++)
                    if (!string.IsNullOrEmpty(state.completedQuestIds[i]))
                        _completed.Add(state.completedQuestIds[i]);

            if (state.activeQuestIds != null)
                for (int i = 0; i < state.activeQuestIds.Length; i++)
                    if (!string.IsNullOrEmpty(state.activeQuestIds[i]) && !_completed.Contains(state.activeQuestIds[i]))
                        _active.Add(state.activeQuestIds[i]);

            // Dựng mảng tiến độ đúng độ dài theo asset hiện tại (an toàn khi asset đổi).
            for (int a = 0; a < _active.Count; a++)
            {
                QuestSO q = GetQuest(_active[a]);
                int len = (q != null && q.objectives != null) ? q.objectives.Length : 0;
                _progress[_active[a]] = new int[len];
            }

            if (state.objectives != null)
            {
                for (int i = 0; i < state.objectives.Length; i++)
                {
                    ObjectiveProgress p = state.objectives[i];
                    if (string.IsNullOrEmpty(p.questId)) continue;
                    if (!_progress.TryGetValue(p.questId, out int[] arr) || arr == null) continue;
                    if (p.objectiveIndex < 0 || p.objectiveIndex >= arr.Length) continue;
                    arr[p.objectiveIndex] = Mathf.Max(0, p.current);
                }
            }
        }

        // ------------------------------------------------------------------
        //  DEBUG
        // ------------------------------------------------------------------

        /// <summary>In toàn bộ trạng thái ra Console — dùng khi test nội dung nhiệm vụ.</summary>
        [ContextMenu("Debug: In trạng thái nhiệm vụ")]
        public void DebugDumpState()
        {
            Debug.Log($"[Quest] Đang theo {_active.Count}, đã xong {_completed.Count}");
            for (int i = 0; i < _active.Count; i++)
            {
                QuestSO q = GetQuest(_active[i]);
                if (q == null) { Debug.LogWarning($"  • {_active[i]} (KHÔNG có asset)"); continue; }
                Debug.Log($"  • {q.displayName} — {GetCompletion01(q) * 100f:0}%");
            }
        }
    }

    /// <summary>Dữ liệu nhiệm vụ ghi vào save (public field để JsonUtility serialize).</summary>
    [Serializable]
    public class QuestSaveState
    {
        public string[] activeQuestIds = new string[0];
        public string[] completedQuestIds = new string[0];
        public QuestManager.ObjectiveProgress[] objectives = new QuestManager.ObjectiveProgress[0];
    }
}
