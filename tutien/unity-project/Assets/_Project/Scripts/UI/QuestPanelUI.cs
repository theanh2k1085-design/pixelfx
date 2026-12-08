using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TuTien
{
    /// <summary>
    /// BẢNG NHIỆM VỤ + TRACKER HUD.
    ///
    /// Hai chế độ trong cùng một script (gọn hơn 2 file):
    ///   • PANEL (bật từ nút "Nhiệm Vụ"): danh sách đang theo, tiến độ từng mục tiêu,
    ///     nút "Nhận" cho nhiệm vụ đủ điều kiện, nút "Bỏ theo dõi".
    ///   • TRACKER (góc phải trên HUD): 1–3 dòng "▸ tên nhiệm vụ  (2/5)".
    ///     Chỉ hiển thị nhiệm vụ có `showInHudTracker`; dòng đầu tiên đậm hơn.
    ///
    /// TỐI ƯU:
    ///   • Chỉ dựng lại khi EventBus.QuestListChanged / QuestProgressChanged.
    ///   • Tiến độ lẻ dùng để cập nhật text tại chỗ (không Destroy/Instantiate).
    ///   • Không Update(); không LINQ.
    ///
    /// GẮN:
    ///   Panel: Canvas_Panels/Panel_Quest (Image nền + CanvasGroup + VerticalLayoutGroup)
    ///   Tracker: Canvas_HUD/SafeArea/QuestTracker (TMP_Text)
    ///   Hai tham chiếu đều có thể để trống — script tự bỏ qua phần không dùng.
    /// </summary>
    public class QuestPanelUI : MonoBehaviour
    {
        [Header("Panel (để trống nếu chỉ dùng tracker)")]
        [Tooltip("Object NỘI DUNG panel bị ẩn/hiện. Script nằm trên object CHA luôn active " +
                 "để OnEnable vẫn đăng ký EventBus dù panel đóng — nhờ vậy tracker HUD " +
                 "vẫn cập nhật realtime khi người chơi không mở bảng.")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Transform listContainer;
        [SerializeField] private GameObject questEntryPrefab;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private TMP_Text emptyText;

        [Header("Tracker HUD (để trống nếu không dùng)")]
        [SerializeField] private TMP_Text trackerText;
        [SerializeField] private int trackerMaxLines = 3;

        private QuestManager _quests;
        private readonly List<GameObject> _spawned = new List<GameObject>(8);
        private float _refreshTimer;

        private void Awake()
        {
            // Nếu chỉ dùng tracker (không có panel), panelRoot để trống ⇒ mọi thao tác panel bị bỏ qua.
            if (canvasGroup == null && panelRoot != null) canvasGroup = panelRoot.GetComponent<CanvasGroup>();
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            Hide();
        }

        /// <summary>Panel có đang mở không (an toàn khi panelRoot null).</summary>
        private bool IsPanelOpen => panelRoot != null && panelRoot.activeSelf;

        private void OnEnable()
        {
            EventBus.QuestListChanged += HandleListChanged;
            EventBus.QuestProgressChanged += HandleProgress;
            EventBus.QuestAccepted += HandleQuestAccepted;
            EventBus.QuestCompleted += HandleQuestCompleted;
        }

        private void OnDisable()
        {
            EventBus.QuestListChanged -= HandleListChanged;
            EventBus.QuestProgressChanged -= HandleProgress;
            EventBus.QuestAccepted -= HandleQuestAccepted;
            EventBus.QuestCompleted -= HandleQuestCompleted;
        }

        // Nhận nhiệm vụ mới: tracker phải hiện ngay (kể cả khi panel đang đóng).
        private void HandleQuestAccepted(string questId) => RefreshTracker();

        // Hoàn thành: hiện dòng chúc mừng ngắn, tracker cập nhật, panel (nếu mở) dựng lại.
        private void HandleQuestCompleted(string questId)
        {
            QuestManager qm = _quests != null ? _quests : QuestManager.Instance;
            QuestSO q = qm != null ? qm.GetQuest(questId) : null;
            if (q != null && trackerText != null)
                trackerText.text = $"✦ HOÀN THÀNH: {q.displayName}";

            RefreshTracker();
            _refreshTimer = 0.2f;
        }

        // ------------------------------------------------------------------

        private void HandleListChanged()
        {
            if (IsPanelOpen) Rebuild();
            RefreshTracker();
        }

        private void HandleProgress(string questId, float completion01)
        {
            // Cập nhật tracker ngay (rẻ), panel dựng lại 0.2 s sau để tránh spam khi
            // một đòn giết quái làm nhiều mục tiêu cùng tăng.
            RefreshTracker();
            _refreshTimer = 0.2f;
        }

        private void Update()
        {
            if (_refreshTimer <= 0f) return;
            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer > 0f) return;
            _refreshTimer = 0f;
            if (IsPanelOpen) Rebuild();
        }

        // ------------------------------------------------------------------
        //  MỞ / ĐÓNG
        // ------------------------------------------------------------------

        public void Open()
        {
            _quests = QuestManager.Instance != null ? QuestManager.Instance : FindObjectOfType<QuestManager>();
            if (_quests == null)
            {
                EventBus.RaiseToast("Chưa có hệ thống nhiệm vụ trong scene.");
                return;
            }

            if (panelRoot != null) panelRoot.SetActive(true);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }
            Rebuild();
        }

        public void Close() => Hide();

        private void Hide()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
            // Chỉ ẩn NỘI DUNG — object chứa script (host) luôn active để còn nhận event.
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        // ------------------------------------------------------------------
        //  DỰNG DANH SÁCH
        // ------------------------------------------------------------------

        private void Rebuild()
        {
            if (questEntryPrefab == null || listContainer == null || _quests == null) return;

            for (int i = _spawned.Count - 1; i >= 0; i--)
                if (_spawned[i] != null) Destroy(_spawned[i]);
            _spawned.Clear();

            int shown = 0;
            IReadOnlyList<string> active = _quests.ActiveQuestIds;

            for (int i = 0; i < active.Count; i++)
            {
                QuestSO quest = _quests.GetQuest(active[i]);
                if (quest == null) continue;
                SpawnEntry(quest);
                shown++;
            }

            // Nhiệm vụ đang mở khoá nhưng chưa nhận → vẫn hiện để người chơi biết mà nhận.
            // (autoAccept = false mới cần tới phần này.)
            QuestSO[] all = GetAllQuests();
            for (int i = 0; i < all.Length; i++)
            {
                QuestSO q = all[i];
                if (q == null) continue;
                if (_quests.IsActive(q.questId) || _quests.IsCompleted(q.questId)) continue;
                if (!_quests.IsUnlocked(q)) continue;
                if (q.category == QuestCategory.Ngay) continue;   // nhiệm vụ ngày nhận ở NPC
                SpawnEntry(q);
                shown++;
            }

            if (headerText != null)
                headerText.text = $"NHIỆM VỤ ({shown})";

            if (emptyText != null)
                emptyText.gameObject.SetActive(shown == 0);
        }

        private void SpawnEntry(QuestSO quest)
        {
            GameObject go = Instantiate(questEntryPrefab, listContainer);
            _spawned.Add(go);

            var labels = go.GetComponentsInChildren<TMP_Text>(true);
            bool active = _quests.IsActive(quest.questId);

            // Quy ước thứ tự TMP trong prefab entry:
            //   [0] tên nhiệm vụ
            //   [1] mô tả / dòng mục tiêu hiện tại
            //   [2] tiến độ "2/5"
            if (labels.Length > 0) labels[0].text = quest.displayName;
            if (labels.Length > 1) labels[1].text = active
                ? DescribeCurrentObjective(quest)
                : quest.description;
            if (labels.Length > 2) labels[2].text = active
                ? $"{Mathf.RoundToInt(_quests.GetCompletion01(quest) * 100f)}%"
                : "SẴN SÀNG";

            var btn = go.GetComponent<Button>();
            if (btn == null) return;

            if (active)
            {
                // Đang theo: bấm để bỏ theo dõi (giữ tiến độ).
                btn.onClick.AddListener(() =>
                {
                    _quests.AbandonQuest(quest.questId);
                    Rebuild();
                });
            }
            else
            {
                btn.onClick.AddListener(() =>
                {
                    _quests.AcceptQuest(quest);
                    Rebuild();
                });
            }
        }

        /// <summary>Mô tả mục tiêu CHƯA XONG đầu tiên — hiển thị dạng "Giết Yêu Thú Lang 2/5".</summary>
        private string DescribeCurrentObjective(QuestSO quest)
        {
            if (quest.objectives == null || quest.objectives.Length == 0) return quest.description;

            for (int i = 0; i < quest.objectives.Length; i++)
            {
                QuestObjective o = quest.objectives[i];
                if (o == null) continue;
                int need = Mathf.Max(1, o.requiredCount);
                int cur = _quests.GetProgress(quest.questId, i);
                if (cur < need) return $"{DescribeType(o)}  {cur}/{need}";
            }

            return "Hoàn thành — trả nhiệm vụ!";
        }

        private static string DescribeType(QuestObjective o)
        {
            switch (o.type)
            {
                case QuestObjectiveType.KillEnemy: return $"Diệt {Pretty(o.targetId, "yêu thú")}";
                case QuestObjectiveType.CollectItem: return $"Thu thập {Pretty(o.targetId, "vật phẩm")}";
                case QuestObjectiveType.ReachStage: return $"Đạt bậc cảnh giới {o.requiredGlobalStage}";
                case QuestObjectiveType.BrewPill: return "Luyện đan thành công";
                case QuestObjectiveType.MeditateSeconds: return "Tĩnh tọa";
                case QuestObjectiveType.Breakthrough: return "Đột phá thành công";
                case QuestObjectiveType.UseItem: return "Sử dụng vật phẩm";
                default: return "Mục tiêu";
            }
        }

        /// <summary>Biến "yeu_thu_lang" thành "yeu thu lang" cho dễ đọc khi chưa có bảng tên.</summary>
        private static string Pretty(string id, string fallback)
        {
            if (string.IsNullOrEmpty(id)) return fallback;
            return id.Replace('_', ' ');
        }

        /// <summary>Toàn bộ QuestSO trong game — ưu tiên GameBalance (nguồn dữ liệu chuẩn).</summary>
        private static QuestSO[] GetAllQuests()
        {
            GameBalance balance = GameManager.Instance != null ? GameManager.Instance.Balance
                : GameBalance.LoadOrDefault(null);

            if (balance != null && balance.quests != null && balance.quests.Length > 0)
                return balance.quests;

            // Dự phòng: quét thư mục Resources/Data/Quests (nếu người dùng không dùng GameBalance).
            QuestSO[] loaded = Resources.LoadAll<QuestSO>("Data/Quests");
            return loaded != null ? loaded : new QuestSO[0];
        }

        // ------------------------------------------------------------------
        //  TRACKER HUD
        // ------------------------------------------------------------------

        private void RefreshTracker()
        {
            if (trackerText == null) return;

            QuestManager qm = _quests != null ? _quests : QuestManager.Instance;
            if (qm == null) { trackerText.text = string.Empty; return; }

            IReadOnlyList<string> active = qm.ActiveQuestIds;
            if (active.Count == 0) { trackerText.text = string.Empty; return; }

            var sb = new System.Text.StringBuilder(160);
            int lines = 0;

            for (int i = 0; i < active.Count && lines < trackerMaxLines; i++)
            {
                QuestSO q = qm.GetQuest(active[i]);
                if (q == null || !q.showInHudTracker) continue;

                int pct = Mathf.RoundToInt(qm.GetCompletion01(q) * 100f);
                if (lines > 0) sb.Append('\n');
                sb.Append("▸ ").Append(q.displayName).Append("  ").Append(pct).Append('%');
                lines++;
            }

            trackerText.text = sb.ToString();
        }

        /// <summary>Gọi khi mở game / sau khi nạp save để tracker có dữ liệu ngay.</summary>
        public void RefreshAll()
        {
            RefreshTracker();
            if (IsPanelOpen) Rebuild();
        }
    }
}
