using UnityEngine;
using UnityEngine.SceneManagement;

namespace TuTien
{
    /// <summary>
    /// CỔNG BÍ CẢNH — đứng gần bấm "Tương Tác" để chuyển scene (dùng chung nút với hái thảo).
    ///
    /// Luồng: Player chạm cổng → Interact() → lưu game → ScreenFader.FadeOut → LoadScene.
    /// Lưu trước khi chuyển scene để không mất tiến trình nếu game bị kill giữa lúc load.
    ///
    /// GẮN: Prefab Portal (SpriteRenderer cổng + BoxCollider2D IsTrigger, layer Interactable).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ScenePortal : MonoBehaviour, IInteractable
    {
        [Header("Chuyển cảnh")]
        [SerializeField] private string targetSceneName = "SecretRealm_01";
        [SerializeField] private string prompt = "Tiến vào bí cảnh";
        [Tooltip("Tắt nếu cổng quay về (bí cảnh → động phủ).")]
        [SerializeField] private bool saveBeforeLoad = true;

        [Header("Điều kiện (tuỳ chọn)")]
        [Tooltip("Cần đạt bậc cảnh giới này mới vào được (0 = không cần).")]
        [SerializeField] private int requiredGlobalStage;

        /// <summary>Tên hiển thị trên nút Tương Tác.</summary>
        public string DisplayName => prompt;

        public void Interact(GameObject interactor)
        {
            if (requiredGlobalStage > 0 && GameManager.Instance != null && GameManager.Instance.Cultivation != null)
            {
                int stage = GameManager.Instance.Cultivation.GlobalStage;
                if (stage < requiredGlobalStage)
                {
                    EventBus.RaiseToast($"Cần đạt bậc {requiredGlobalStage} mới vào được.");
                    return;
                }
            }

            if (string.IsNullOrEmpty(targetSceneName))
            {
                Debug.LogWarning("[ScenePortal] Chưa đặt tên scene đích.");
                return;
            }

            if (saveBeforeLoad && GameManager.Instance != null && GameManager.Instance.Save != null)
                GameManager.Instance.Save.SaveGame(SaveReason.Manual);

            // Khoá điều khiển để người chơi không bấm 2 lần trong lúc fade.
            var player = GameManager.Instance != null ? GameManager.Instance.PlayerStats : null;
            if (player != null)
            {
                var controller = player.GetComponent<PlayerController>();
                if (controller != null) controller.SetControlLocked(true);
            }

            if (ScreenFader.Instance != null)
                ScreenFader.Instance.LoadSceneWithFade(targetSceneName);
            else
                SceneManager.LoadScene(targetSceneName);
        }
    }
}
