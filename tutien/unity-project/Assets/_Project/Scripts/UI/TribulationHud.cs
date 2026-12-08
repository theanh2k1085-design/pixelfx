using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TuTien
{
    /// <summary>
    /// HUD ĐỘ KIẾP: hiện giai đoạn, đếm đạo sét, thanh "kiếp khí", nút dùng pháp bảo hộ thân.
    /// Chỉ hoạt động khi EventBus phát TribulationStarted → tự hiện/ẩn theo phase.
    /// </summary>
    public class TribulationHud : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text phaseText;
        [SerializeField] private TMP_Text boltText;
        [SerializeField] private Image progressFill;
        [SerializeField] private Button guardianButton;

        [Header("Âm thanh")]
        [SerializeField] private AudioSource warningAudio;

        private int _totalBolts = 1;
        private TribulationStateMachine _machine;

        private void Awake()
        {
            if (root == null) root = gameObject;
            root.SetActive(false);
            if (guardianButton != null) guardianButton.onClick.AddListener(OnGuardianClicked);
        }

        private void OnEnable()
        {
            EventBus.TribulationStarted += OnStarted;
            EventBus.TribulationPhaseChanged += OnPhase;
            EventBus.TribulationBoltStruck += OnBolt;
            EventBus.TribulationEnded += OnEnded;
        }

        private void OnDisable()
        {
            EventBus.TribulationStarted -= OnStarted;
            EventBus.TribulationPhaseChanged -= OnPhase;
            EventBus.TribulationBoltStruck -= OnBolt;
            EventBus.TribulationEnded -= OnEnded;
        }

        private void OnStarted(TribulationInfo info)
        {
            _totalBolts = Mathf.Max(1, info.Bolts);
            _machine = FindObjectOfType<TribulationStateMachine>();
            root.SetActive(true);
            if (warningAudio != null) warningAudio.Play();
            if (guardianButton != null) guardianButton.gameObject.SetActive(true);
            UpdateBoltText(0);
        }

        private void OnPhase(TribulationPhase phase)
        {
            if (phaseText == null) return;
            switch (phase)
            {
                case TribulationPhase.Preparing: phaseText.text = "TỤ LINH…"; break;
                case TribulationPhase.CloudGathering: phaseText.text = "KIẾP VÂN TỤ HỘI"; break;
                case TribulationPhase.MentalDemon: phaseText.text = "TÂM MA KIẾP — giữ vững đạo tâm!"; break;
                case TribulationPhase.Strike: phaseText.text = "LÔI KIẾP GIÁNG THẾ!"; break;
                case TribulationPhase.Rest: phaseText.text = "Chuẩn bị đạo sét kế tiếp…"; break;
                case TribulationPhase.Result: phaseText.text = "KẾT THÚC"; break;
            }

            // Nút pháp bảo mờ dần khi đang Rest để người chơi biết thời điểm dùng đẹp nhất.
            if (guardianButton != null)
                guardianButton.interactable = phase == TribulationPhase.Strike || phase == TribulationPhase.Rest;
        }

        private void OnBolt(int boltIndex)
        {
            UpdateBoltText(boltIndex);
            if (progressFill != null)
                progressFill.fillAmount = Mathf.Clamp01((float)boltIndex / _totalBolts);
        }

        private void UpdateBoltText(int current)
        {
            if (boltText != null) boltText.text = $"Lôi kiếp: {current} / {_totalBolts} đạo";
        }

        private void OnEnded(bool success, string message)
        {
            if (phaseText != null) phaseText.text = message;
            if (guardianButton != null) guardianButton.gameObject.SetActive(false);
            // Không ẩn ngay: để người chơi đọc kết quả 1.6 s.
            StartCoroutine(HideAfter(1.6f));
        }

        private System.Collections.IEnumerator HideAfter(float s)
        {
            yield return new WaitForSeconds(s);
            root.SetActive(false);
        }

        private void OnGuardianClicked()
        {
            if (_machine != null) _machine.UseGuardianTreasure();
        }
    }
}
