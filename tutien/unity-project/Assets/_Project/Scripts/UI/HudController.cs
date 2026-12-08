using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TuTien
{
    /// <summary>
    /// HUD CHÍNH (thanh Khí Huyết, Linh Lực, Tu Vi + tên cảnh giới + nút Đột Phá).
    ///
    /// NGUYÊN TẮC:
    ///   - UI chỉ LẮNG NGHE EventBus, không tham chiếu trực tiếp CultivationManager/CharacterStats.
    ///     ⇒ đổi logic game không phải sửa UI, và UI test được độc lập.
    ///   - Update text TMP chỉ khi giá trị hiển thị thực sự đổi (dùng int caching)
    ///     ⇒ TMP không rebuild mesh mỗi frame ⇒ tiết kiệm pin.
    ///   - Thanh fill dùng Image.fillAmount (Radial/Filled) — 1 draw call mỗi thanh.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        [Header("Thanh Khí Huyết")]
        [SerializeField] private Image healthFill;
        [SerializeField] private TMP_Text healthText;

        [Header("Thanh Linh Lực")]
        [SerializeField] private Image spiritFill;
        [SerializeField] private TMP_Text spiritText;

        [Header("Thanh Tu Vi")]
        [SerializeField] private Image cultivationFill;
        [SerializeField] private TMP_Text cultivationText;
        [SerializeField] private TMP_Text rateText;

        [Header("Cảnh giới")]
        [SerializeField] private TMP_Text realmText;
        [SerializeField] private TMP_Text stageIndexText;

        [Header("Nút")]
        [SerializeField] private Button breakthroughButton;
        [SerializeField] private CanvasGroup breakthroughCanvasGroup;
        [SerializeField] private Button autoBattleButton;
        [SerializeField] private TMP_Text autoBattleLabel;

        [Header("Mở panel (tuỳ chọn — kéo panel vào là nút hoạt động)")]
        [SerializeField] private InventoryPanelUI inventoryPanel;
        [SerializeField] private AlchemyPanelUI alchemyPanel;
        [SerializeField] private SettingsPanelUI settingsPanel;
        [SerializeField] private ShopPanelUI shopPanel;
        [SerializeField] private Button inventoryButton;
        [SerializeField] private Button alchemyButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button shopButton;

        [Header("Màu")]
        [SerializeField] private Gradient cultivationGradient; // vàng → tím theo tiến độ (tuỳ chọn)

        // ----- Cache giá trị để tránh set text mỗi frame -----
        private int _lastHp = -1, _lastMaxHp = -1, _lastSp = -1, _lastMaxSp = -1;
        private int _lastStage = -1, _lastRate = -1, _lastPercent = -1;
        private bool _lastCanBreakthrough;

        private void OnEnable()
        {
            EventBus.StatsChanged += HandleStats;
            EventBus.CultivationChanged += HandleCultivation;
            EventBus.StageChanged += HandleStage;
            if (breakthroughButton != null) breakthroughButton.onClick.AddListener(OnBreakthroughClicked);
            if (autoBattleButton != null) autoBattleButton.onClick.AddListener(OnAutoBattleClicked);
            if (inventoryButton != null) inventoryButton.onClick.AddListener(OpenInventory);
            if (alchemyButton != null) alchemyButton.onClick.AddListener(OpenAlchemy);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (shopButton != null) shopButton.onClick.AddListener(OpenShop);
        }

        private void OnDisable()
        {
            EventBus.StatsChanged -= HandleStats;
            EventBus.CultivationChanged -= HandleCultivation;
            EventBus.StageChanged -= HandleStage;
            if (breakthroughButton != null) breakthroughButton.onClick.RemoveListener(OnBreakthroughClicked);
            if (autoBattleButton != null) autoBattleButton.onClick.RemoveListener(OnAutoBattleClicked);
            if (inventoryButton != null) inventoryButton.onClick.RemoveListener(OpenInventory);
            if (alchemyButton != null) alchemyButton.onClick.RemoveListener(OpenAlchemy);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
            if (shopButton != null) shopButton.onClick.RemoveListener(OpenShop);
        }

        // ------------------------------------------------------------------

        private void HandleStats(StatSnapshot s)
        {
            int hp = Mathf.CeilToInt(s.Health);
            int maxHp = Mathf.CeilToInt(s.MaxHealth);
            int sp = Mathf.CeilToInt(s.Spirit);
            int maxSp = Mathf.CeilToInt(s.MaxSpirit);

            if (healthFill != null) healthFill.fillAmount = s.Health01;
            if (spiritFill != null) spiritFill.fillAmount = s.Spirit01;

            if (hp != _lastHp || maxHp != _lastMaxHp)
            {
                _lastHp = hp; _lastMaxHp = maxHp;
                if (healthText != null) healthText.text = $"{hp} / {maxHp}";
            }
            if (sp != _lastSp || maxSp != _lastMaxSp)
            {
                _lastSp = sp; _lastMaxSp = maxSp;
                if (spiritText != null) spiritText.text = $"{sp} / {maxSp}";
            }
        }

        private void HandleCultivation(CultivationSnapshot c)
        {
            int percentInt = Mathf.FloorToInt(c.Progress01 * 100f);
            if (cultivationFill != null)
            {
                cultivationFill.fillAmount = c.Progress01;
                if (cultivationGradient != null)
                    cultivationFill.color = cultivationGradient.Evaluate(c.Progress01);
            }

            if (cultivationText != null && percentInt != _lastPercent)
            {
                _lastPercent = percentInt;
                // Định dạng rút gọn: 1.2K / 3.4M để không tràn HUD trên màn 360px.
                cultivationText.text = $"{FormatNumber(c.Current)} / {FormatNumber(c.Required)}  ({percentInt}%)";
            }

            int rate = Mathf.RoundToInt(c.RatePerSecond * 10f);
            if (rateText != null && rate != _lastRate)
            {
                _lastRate = rate;
                rateText.text = c.IsMeditating
                    ? $"+{c.RatePerSecond:0.0} tu vi/giây (Tĩnh tọa)"
                    : $"+{c.RatePerSecond:0.0} tu vi/giây";
            }

            if (c.GlobalStage != _lastStage)
            {
                _lastStage = c.GlobalStage;
                if (realmText != null) realmText.text = c.DisplayName;
                if (stageIndexText != null) stageIndexText.text = $"Bậc {c.GlobalStage}/42";
            }

            // Nút Đột Phá: chỉ sáng khi đủ tu vi và không độ kiếp.
            bool can = c.Current >= c.Required && !c.IsTribulation;
            if (can != _lastCanBreakthrough)
            {
                _lastCanBreakthrough = can;
                if (breakthroughButton != null) breakthroughButton.interactable = can;
                if (breakthroughCanvasGroup != null) breakthroughCanvasGroup.alpha = can ? 1f : 0.45f;
            }
        }

        private void HandleStage(int oldStage, int newStage)
        {
            _lastStage = -1; // ép cập nhật lại tên cảnh giới
        }

        private void OnAutoBattleClicked()
        {
            var player = GameManager.Instance != null ? GameManager.Instance.PlayerStats : null;
            if (player == null) return;
            var auto = player.GetComponent<AutoBattleController>();
            if (auto == null) return;
            auto.ToggleAutoBattle();
            if (autoBattleLabel != null) autoBattleLabel.text = auto.Enabled ? "Treo Máy: BẬT" : "Treo Máy: TẮT";
        }

        private void OnBreakthroughClicked()
        {
            var cultivation = GameManager.Instance != null ? GameManager.Instance.Cultivation : null;
            if (cultivation == null) return;
            cultivation.TryBreakthrough();
        }

        // ------------------------------------------------------------------
        //  MỞ PANEL (không cần viết thêm code — chỉ kéo panel vào Inspector)
        // ------------------------------------------------------------------

        public void OpenInventory()
        {
            if (inventoryPanel == null) { EventBus.RaiseToast("Chưa gán Panel Túi Đồ trong HUD."); return; }
            inventoryPanel.Open();
        }

        public void OpenAlchemy()
        {
            if (alchemyPanel == null) { EventBus.RaiseToast("Chưa gán Panel Luyện Đan trong HUD."); return; }
            alchemyPanel.Open();
        }

        public void OpenSettings()
        {
            if (settingsPanel == null) { EventBus.RaiseToast("Chưa gán Panel Cài Đặt trong HUD."); return; }
            settingsPanel.Open();
        }

        public void OpenShop()
        {
            if (shopPanel == null) { EventBus.RaiseToast("Chưa gán Panel Cửa Hàng trong HUD."); return; }
            shopPanel.Open();
        }

        /// <summary>1 250 → "1.2K"; 3 400 000 → "3.4M". Dùng cho mọi text số của game.</summary>
        public static string FormatNumber(float value)
        {
            if (value >= 100_000_000f) return (value / 1_000_000_000f).ToString("0.##") + "B";
            if (value >= 1_000_000f) return (value / 1_000_000f).ToString("0.##") + "M";
            if (value >= 10_000f) return (value / 1_000f).ToString("0.#") + "K";
            return Mathf.FloorToInt(value).ToString();
        }
    }
}
