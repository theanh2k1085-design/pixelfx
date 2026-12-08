using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// BẢNG LỆNH DEBUG trong game (chỉ bật ở Development Build).
    ///
    /// Vì sao cần: khi test trên điện thoại, bạn KHÔNG có Console như trong Editor.
    /// Một cái nút 3 ngón hoặc phím tắt mở panel cho phép:
    ///   +1000 linh thạch · +tu vi · +đan · nhảy cảnh giới · xoá save · bật FPS
    ///
    /// AN TOÀN:
    ///   - Toàn bộ nằm trong `#if DEVELOPMENT_BUILD || UNITY_EDITOR`.
    ///     Bản release (AAB production) sẽ KHÔNG có code này — không thể bị người chơi lợi dụng.
    ///   - Mở bằng: chạm 3 ngón cùng lúc (mobile) hoặc phím `~` (Editor/chuột phải).
    ///
    /// GẮN: GameObject "=== DEBUG ===" bất kỳ trong scene.
    /// </summary>
    public class DebugConsole : MonoBehaviour
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        [Header("Cấu hình")]
        [Tooltip("Số ngón chạm cùng lúc để mở bảng (mobile). 0 = tắt.")]
        [SerializeField] private int openWithFingerCount = 3;
        [SerializeField] private KeyCode toggleKey = KeyCode.BackQuote;

        private bool _open;
        private GUIStyle _labelStyle;
        private float _fps;

        private void Update()
        {
            // FPS trung bình trượt (không cấp phát).
            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);

            if (Input.GetKeyDown(toggleKey)) _open = !_open;
            if (openWithFingerCount > 0 && Input.touchCount == openWithFingerCount) _open = !_open;
        }

        private void OnGUI()
        {
            // FPS luôn hiện ở góc — rẻ (IMGUI chỉ chạy ở Dev build).
            if (_labelStyle == null)
                _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };

            GUI.color = _fps < 30f ? Color.red : Color.green;
            GUI.Label(new Rect(12f, 12f, 220f, 40f), $"{_fps:0} FPS", _labelStyle);
            GUI.color = Color.white;

            if (!_open) return;

            float w = Mathf.Min(Screen.width - 40f, 720f);
            var rect = new Rect(20f, 60f, w, Screen.height - 120f);
            GUI.Box(rect, "DEBUG (Dev build)");

            GUILayout.BeginArea(new Rect(rect.x + 12f, rect.y + 28f, rect.width - 24f, rect.height - 40f));

            var gm = GameManager.Instance;
            if (gm == null || gm.Cultivation == null)
            {
                GUILayout.Label("GameManager chưa sẵn sàng.");
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label($"Bậc: {gm.Cultivation.GlobalStage} · Tu vi: {gm.Cultivation.CurrentCultivation:0} / {gm.Cultivation.RequiredCultivation:0}");

            if (gm.Inventory != null)
                GUILayout.Label($"Linh thạch: {gm.Inventory.SpiritStones}");

            if (GUILayout.Button("+1.000 linh thạch", GUILayout.Height(56f)))
                gm.Inventory?.AddSpiritStones(1000);

            if (GUILayout.Button("+10.000 tu vi", GUILayout.Height(56f)))
                gm.Cultivation.AddCultivation(10000f);

            if (GUILayout.Button("Nhảy +5 bậc (test cảnh giới)", GUILayout.Height(56f)))
            {
                for (int i = 0; i < 5; i++) gm.Cultivation.DebugForceStageUp();
            }

            if (GUILayout.Button("+3 Hồi Huyết Đan", GUILayout.Height(56f)))
                gm.Inventory?.AddItem("pill_hoi_huyet_1", 3, silent: true, quality: 1);

            if (GUILayout.Button("+5 Linh Thảo", GUILayout.Height(56f)))
                gm.Inventory?.AddItem("herb_linh_thao", 5, silent: true);

            if (GUILayout.Button("Bật/tắt Treo Máy", GUILayout.Height(56f)))
            {
                var auto = gm.PlayerStats != null ? gm.PlayerStats.GetComponent<AutoBattleController>() : null;
                auto?.ToggleAutoBattle();
            }

            if (GUILayout.Button("Lưu game ngay", GUILayout.Height(56f)))
                gm.Save?.SaveGame(SaveReason.Manual);

            if (GUILayout.Button("XOÁ SAVE + thoát", GUILayout.Height(56f)))
            {
                gm.Save?.DeleteSave();
                Application.Quit();
            }

            GUILayout.Space(12f);
            GUILayout.Label($"Platform: {Application.platform} · Unity {Application.unityVersion}");
            GUILayout.Label($"Screen: {Screen.width}×{Screen.height} · safeArea: {Screen.safeArea}");

            GUILayout.EndArea();
        }
#else
        private void Awake()
        {
            // Bản release: tự huỷ để chắc chắn không còn object vô dụng trong scene.
            Destroy(gameObject);
        }
#endif
    }
}
