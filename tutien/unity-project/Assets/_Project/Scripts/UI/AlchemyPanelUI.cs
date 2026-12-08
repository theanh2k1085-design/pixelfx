using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TuTien
{
    /// <summary>
    /// PANEL LUYỆN ĐAN — "mini-game khống hỏa": giữ đúng nhịp để rơi vào vùng vàng.
    ///
    /// LUỒNG:
    ///   1. Chọn 1 trong các RecipeSO (chỉ hiện recipe đủ nguyên liệu).
    ///   2. Bấm "Khai Lò" → lò chạy `brewDuration` giây, thanh hỏa hầu chạy 0→1.
    ///   3. Vùng vàng nằm ở `PerfectZoneCenter ± PerfectZoneRadius` — bấm "Ngưng Đan" khi con trỏ ở đó.
    ///   4. Kết quả: phẩm chất (Hạ/Trung/Thượng/Cực) + số lượng + EXP luyện đan.
    ///
    /// TỐI ƯU: script KHÔNG chạy Update khi panel đóng (enabled = false); khi lò chạy chỉ 1 phép
    /// gán fillAmount/frame — không cấp phát.
    ///
    /// GẮN: Panel_Alchemy (CanvasGroup). Slot recipe là prefab RecipeSlotUI.
    /// </summary>
    public class AlchemyPanelUI : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Transform recipeList;
        [SerializeField] private GameObject recipeSlotPrefab;
        [SerializeField] private Button brewButton;
        [SerializeField] private Button captureButton;
        [SerializeField] private Button closeButton;

        [Header("Lò")]
        [SerializeField] private Image fireBar;          // Fill Image (Type = Filled, Horizontal)
        [SerializeField] private Image perfectZone;      // Image mờ đánh dấu vùng vàng
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text timerText;

        [Header("Kết quả")]
        [SerializeField] private CanvasGroup resultGroup;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private Button resultCloseButton;

        private AlchemySystem _alchemy;
        private RecipeSO _selected;
        private bool _brewing;

        // ------------------------------------------------------------------

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (brewButton != null) brewButton.onClick.AddListener(OnBrewClicked);
            if (captureButton != null) captureButton.onClick.AddListener(OnCaptureClicked);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (resultCloseButton != null) resultCloseButton.onClick.AddListener(HideResult);

            Hide();
            HideResult();
        }

        private void OnEnable()  => EventBus.AlchemyCompleted += OnAlchemyFinished;
        private void OnDisable() => EventBus.AlchemyCompleted -= OnAlchemyFinished;

        // ------------------------------------------------------------------
        //  MỞ / ĐÓNG
        // ------------------------------------------------------------------

        public void Open()
        {
            // GameManager không giữ Alchemy (nó là scene system) — tìm trực tiếp, fallback về Player.
            _alchemy = FindObjectOfType<AlchemySystem>();
            if (_alchemy == null) { EventBus.RaiseToast("Chưa có hệ thống luyện đan."); return; }

            gameObject.SetActive(true);
            if (canvasGroup != null) { canvasGroup.alpha = 1f; canvasGroup.blocksRaycasts = true; canvasGroup.interactable = true; }

            BuildRecipeList();
            HideResult();
            SetBrewing(false);
            if (statusText != null) statusText.text = "Chọn đơn thuốc rồi khai lò.";
        }

        public void Close()
        {
            if (_brewing)
            {
                EventBus.RaiseToast("Lò đang cháy — đợi đan chín đã!");
                return;
            }
            Hide();
        }

        private void Hide()
        {
            if (canvasGroup != null) { canvasGroup.alpha = 0f; canvasGroup.blocksRaycasts = false; canvasGroup.interactable = false; }
            gameObject.SetActive(false);
        }

        private void HideResult()
        {
            if (resultGroup != null) { resultGroup.alpha = 0f; resultGroup.blocksRaycasts = false; }
        }

        // ------------------------------------------------------------------
        //  DANH SÁCH ĐƠN THUỐC
        // ------------------------------------------------------------------

        private void BuildRecipeList()
        {
            if (recipeSlotPrefab == null || recipeList == null || _alchemy == null) return;

            // Xoá slot cũ (panel ít khi mở, tối đa 8 recipe → chấp nhận được; nếu nhiều hơn
            // hãy dùng pool như InventoryPanelUI).
            for (int i = recipeList.childCount - 1; i >= 0; i--)
                Destroy(recipeList.GetChild(i).gameObject);

            RecipeSO[] recipes = _alchemy.Recipes;
            for (int r = 0; r < recipes.Length; r++)
            {
                RecipeSO recipe = recipes[r];
                if (recipe == null) continue;

                GameObject go = Instantiate(recipeSlotPrefab, recipeList);
                var btn = go.GetComponent<Button>();
                var label = go.GetComponentInChildren<TMP_Text>();

                bool canBrew = _alchemy.CanBrew(recipe, out string reason);
                if (label != null)
                    label.text = canBrew
                        ? $"{recipe.displayName}\n<size=70%>{DescribeRecipe(recipe)}</size>"
                        : $"<color=#888>{recipe.displayName}\n<size=70%>{reason}</size></color>";

                if (btn != null)
                {
                    btn.interactable = canBrew;
                    RecipeSO captured = recipe;
                    btn.onClick.AddListener(() => SelectRecipe(captured));
                }
            }
        }

        /// <summary>Mô tả ngắn: nguyên liệu + thời gian lò.</summary>
        private static string DescribeRecipe(RecipeSO recipe)
        {
            var sb = new System.Text.StringBuilder(64);
            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                var ing = recipe.ingredients[i];
                if (ing.item == null) continue;
                if (sb.Length > 0) sb.Append(" + ");
                sb.Append(ing.item.displayName).Append(" ×").Append(ing.count);
            }
            sb.Append(" · ").Append(recipe.brewDuration.ToString("0")).Append("s");
            return sb.ToString();
        }

        private void SelectRecipe(RecipeSO recipe)
        {
            _selected = recipe;
            if (statusText != null)
                statusText.text = $"Đã chọn: {recipe.displayName} — bấm Khai Lò.";
        }

        // ------------------------------------------------------------------
        //  LUYỆN
        // ------------------------------------------------------------------

        private void OnBrewClicked()
        {
            if (_alchemy == null) return;
            if (_selected == null) { EventBus.RaiseToast("Chưa chọn đơn thuốc."); return; }
            if (_brewing) return;

            // StartBrew tự báo lỗi qua EventBus.RaiseToast(reason) nếu không đủ điều kiện.
            if (!_alchemy.StartBrew(_selected))
            {
                BuildRecipeList();
                return;
            }

            SetBrewing(true);
        }

        private void OnCaptureClicked()
        {
            if (_alchemy == null || !_brewing) return;
            _alchemy.CaptureNow();   // đúng lúc = vùng vàng; sớm/muộn = giảm chất lượng
        }

        private void OnAlchemyFinished(AlchemyResult result)
        {
            SetBrewing(false);

            if (resultText != null)
            {
                if (result.Success)
                {
                    Color qc = QualityColors.Get((ItemQuality)Mathf.Clamp(result.Quality, 0, 6));
                    ItemSO outDef = GameBalance.Instance != null ? GameBalance.Instance.GetItem(result.OutputItemId) : null;
                    string outName = outDef != null ? outDef.displayName : result.OutputItemId;
                    resultText.text =
                        $"<size=120%><color=#{ColorUtility.ToHtmlStringRGB(qc)}>{result.QualityLabel}</color></size>\n" +
                        $"Nhận <b>{outName} ×{result.Count}</b>\n" +
                        $"Độ chính xác hỏa hầu: {result.QualityScore * 100f:0}%  ·  +{result.ExpGained} EXP luyện đan";
                }
                else
                {
                    resultText.text = "<color=#E0533D>Lò nổ!</color>\nNguyên liệu tan thành tro.";
                }
            }

            if (resultGroup != null) { resultGroup.alpha = 1f; resultGroup.blocksRaycasts = true; }
            BuildRecipeList();
        }

        private void SetBrewing(bool brewing)
        {
            _brewing = brewing;
            if (brewButton != null) brewButton.gameObject.SetActive(!brewing);
            if (captureButton != null) captureButton.gameObject.SetActive(brewing);

            if (!brewing)
            {
                if (fireBar != null) fireBar.fillAmount = 0f;
                if (timerText != null) timerText.text = string.Empty;
            }
        }

        // ------------------------------------------------------------------
        //  VẼ THANH HỎA HẦU
        // ------------------------------------------------------------------

        private void Update()
        {
            if (!_brewing || _alchemy == null) return;

            // fillAmount 0..1 theo thời gian chạy lò.
            if (fireBar != null) fireBar.fillAmount = _alchemy.FireBar01;

            if (timerText != null)
                timerText.text = $"{Mathf.CeilToInt(_alchemy.RemainingSeconds)}s";

            // Vùng vàng: neo theo center ± radius (đặt 1 lần lúc mở cũng được, nhưng recipe đổi
            // giữa chừng thì cần cập nhật — đặt mỗi frame rẻ hơn tìm bug).
            if (perfectZone != null)
            {
                var rt = perfectZone.rectTransform;
                var parentRt = rt.parent as RectTransform;
                if (parentRt != null)
                {
                    float w = parentRt.rect.width;
                    float left = (_alchemy.PerfectZoneCenter - _alchemy.PerfectZoneRadius) * w;
                    float width = _alchemy.PerfectZoneRadius * 2f * w;
                    rt.anchorMin = new Vector2(0f, 0f);
                    rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 0.5f);
                    rt.anchoredPosition = new Vector2(left, 0f);
                    rt.sizeDelta = new Vector2(width, 0f);
                }
            }

            // Nút "Ngưng Đan" chỉ bấm được 1 lần trong mỗi lò.
            if (captureButton != null) captureButton.interactable = _alchemy.CanCaptureNow;
        }
    }
}
