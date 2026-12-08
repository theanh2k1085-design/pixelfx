using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TuTien
{
    /// <summary>
    /// PANEL CÀI ĐẶT: âm lượng, haptics, tiết kiệm pin (30 FPS), tự tu luyện offline.
    /// Ghi thẳng vào SaveManager.Settings và áp dụng ngay (không cần restart).
    /// </summary>
    public class SettingsPanelUI : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Slider masterVolume;
        [SerializeField] private Slider musicVolume;
        [SerializeField] private Toggle hapticsToggle;
        [SerializeField] private Toggle batterySaverToggle;
        [SerializeField] private Toggle offlineToggle;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text versionText;

        private SaveManager _save;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            _save = GameManager.Instance != null ? GameManager.Instance.Save : FindObjectOfType<SaveManager>();

            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (masterVolume != null) masterVolume.onValueChanged.AddListener(v => Apply(s => s.masterVolume = v));
            if (musicVolume != null) musicVolume.onValueChanged.AddListener(v => Apply(s => s.musicVolume = v));
            if (hapticsToggle != null) hapticsToggle.onValueChanged.AddListener(v => Apply(s => s.hapticsEnabled = v));
            if (batterySaverToggle != null) batterySaverToggle.onValueChanged.AddListener(v => Apply(s => s.batterySaver = v));
            if (offlineToggle != null) offlineToggle.onValueChanged.AddListener(v => Apply(s => s.autoCultivateOffline = v));

            if (versionText != null)
                versionText.text = $"v{Application.version} · Unity {Application.unityVersion}";

            Hide();
        }

        public void Open()
        {
            _save = GameManager.Instance != null && GameManager.Instance.Save != null
                ? GameManager.Instance.Save
                : FindObjectOfType<SaveManager>();
            if (_save == null) return;

            var s = _save.Settings;
            if (masterVolume != null) masterVolume.SetValueWithoutNotify(s.masterVolume);
            if (musicVolume != null) musicVolume.SetValueWithoutNotify(s.musicVolume);
            if (hapticsToggle != null) hapticsToggle.SetIsOnWithoutNotify(s.hapticsEnabled);
            if (batterySaverToggle != null) batterySaverToggle.SetIsOnWithoutNotify(s.batterySaver);
            if (offlineToggle != null) offlineToggle.SetIsOnWithoutNotify(s.autoCultivateOffline);

            gameObject.SetActive(true);
            if (canvasGroup != null) { canvasGroup.alpha = 1f; canvasGroup.blocksRaycasts = true; canvasGroup.interactable = true; }
        }

        public void Close()
        {
            if (_save != null) _save.SaveGame(SaveReason.Manual);
            Hide();
        }

        private void Hide()
        {
            if (canvasGroup != null) { canvasGroup.alpha = 0f; canvasGroup.blocksRaycasts = false; canvasGroup.interactable = false; }
            gameObject.SetActive(false);
        }

        /// <summary>Append 1 thay đổi vào SettingsState rồi áp dụng + lưu (không lưu file mỗi lần kéo slider).</summary>
        private void Apply(System.Action<SettingsState> change)
        {
            if (_save == null) return;
            change(_save.Settings);
            _save.ApplySettings();
        }
    }
}
