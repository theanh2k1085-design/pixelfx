using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// LUYỆN ĐAN – thanh hỏa hầu 3 vùng + bấm "Ngưng Đan" đúng thời điểm.
    ///
    /// CƠ CHẾ (theo Giai đoạn 6 của tài liệu):
    ///   1. Kiểm tra nguyên liệu (RecipeSO.CanCraft).
    ///   2. Lò chạy `brewDuration` giây; thanh hỏa hầu chạy qua các vùng:
    ///        Lửa nhỏ (0..0.35) → Lửa vừa (0.35..0.7) → Lửa lớn (0.7..1.0)
    ///   3. "Vùng vàng" xuất hiện quanh `perfectWindow` quanh mốc 0.62 (Lửa vừa, gần Lửa lớn).
    ///      Bấm "Ngưng Đan" trong vùng vàng ⇒ Cực phẩm; lệch ra ⇒ phẩm chất giảm dần.
    ///   4. Không bấm kịp ⇒ đan tự chín, tỉ lệ phế đan cao.
    ///
    /// CÔNG THỨC:
    ///   fireAccuracy = 1 − |t_captured − perfectMoment| / perfectWindow  (kẹp 0..1)
    ///   qualityScore = Clamp01( (Σ potency / requiredPotency) × (0.6 + 0.4 × fireAccuracy) )
    ///   qualityLabel: ≥0.9 Cực phẩm · ≥0.7 Thượng phẩm · ≥0.45 Trung phẩm · else Phế đan
    /// </summary>
    public class AlchemySystem : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private GameBalance balance;
        [SerializeField] private InventorySystem inventory;

        [Header("Cấu hình")]
        [Tooltip("Mốc thời gian lý tưởng (0..1) của thanh hỏa hầu.")]
        [Range(0f, 1f)] [SerializeField] private float perfectMoment = 0.62f;

        [Header("Luyện Đan Sư")]
        [SerializeField] private int alchemyLevel = 1;
        [SerializeField] private int alchemyExp;

        // ----- Runtime -----
        private Coroutine _brewRoutine;
        private RecipeSO _activeRecipe;
        private float _elapsed;
        private bool _waitingForCapture;
        private float _capturedTime01 = -1f;
        private AlchemyResult _pendingResult;

        public bool IsBrewing => _brewRoutine != null;
        public RecipeSO ActiveRecipe => _activeRecipe;
        public float Progress01 => _activeRecipe != null && _activeRecipe.brewDuration > 0f
            ? Mathf.Clamp01(_elapsed / _activeRecipe.brewDuration) : 0f;
        public float FireBar01 => Progress01;
        public float PerfectMoment => perfectMoment;
        public float PerfectWindow01 => _activeRecipe != null && _activeRecipe.brewDuration > 0f
            ? _activeRecipe.perfectWindow / _activeRecipe.brewDuration : 0.08f;
        public int AlchemyLevel => alchemyLevel;
        public int AlchemyExp => alchemyExp;

        /// <summary>Toàn bộ đan phương có trong GameBalance (tiện cho UI liệt kê).</summary>
        public RecipeSO[] Recipes => balance != null && balance.recipes != null ? balance.recipes : System.Array.Empty<RecipeSO>();

        /// <summary>0..1 — vị trí vùng vàng trên thanh hỏa hầu (để UI vẽ PerfectZone).</summary>
        public float PerfectZoneCenter => perfectMoment;
        /// <summary>Bán kính vùng vàng (0..1) — vẽ Image mờ rộng đúng bằng vùng này.</summary>
        public float PerfectZoneRadius => PerfectWindow01;
        /// <summary>Còn bao nhiêu giây nữa thì lò chín (UI hiển thị).</summary>
        public float RemainingSeconds => _activeRecipe != null ? Mathf.Max(0f, _activeRecipe.brewDuration - _elapsed) : 0f;
        /// <summary>Có đang trong "cửa sổ bấm Ngưng Đan" không (UI bật nút).</summary>
        public bool CanCaptureNow => _waitingForCapture && _capturedTime01 < 0f;

        public event Action<AlchemyResult> BrewFinished;

        private void Awake()
        {
            if (balance == null) balance = GameManager.Instance != null ? GameManager.Instance.Balance : GameBalance.LoadOrDefault(null);
            if (inventory == null) inventory = GameManager.Instance != null ? GameManager.Instance.Inventory : FindObjectOfType<InventorySystem>();
        }

        // ------------------------------------------------------------------
        //  BẮT ĐẦU MẺ
        // ------------------------------------------------------------------

        /// <summary>Kiểm tra có thể luyện đan phương này không (trả về lý do nếu không).</summary>
        public bool CanBrew(RecipeSO recipe, out string reason)
        {
            reason = null;
            if (recipe == null) { reason = "Chưa chọn đan phương."; return false; }
            if (IsBrewing) { reason = "Lò đang cháy, chờ mẻ này xong đã."; return false; }
            if (alchemyLevel < recipe.requiredAlchemyLevel)
            {
                reason = $"Cần Luyện Đan Sư cấp {recipe.requiredAlchemyLevel}.";
                return false;
            }
            if (!recipe.CanCraft(inventory.CountsById(), out string missing))
            {
                reason = "Thiếu nguyên liệu: " + missing;
                return false;
            }
            float potency = recipe.TotalPotency(inventory.CountsById());
            if (potency < recipe.requiredPotency * 0.5f)
            {
                reason = $"Dược lực quá yếu ({potency:0}/{recipe.requiredPotency:0}).";
                return false;
            }
            return true;
        }

        /// <summary>Bắt đầu một mẻ. UI gọi sau khi người chơi chọn đan phương + bấm "Khai Lò".</summary>
        public bool StartBrew(RecipeSO recipe)
        {
            if (!CanBrew(recipe, out string reason))
            {
                EventBus.RaiseToast(reason);
                return false;
            }

            _activeRecipe = recipe;
            _elapsed = 0f;
            _capturedTime01 = -1f;
            _waitingForCapture = false;

            // Trừ nguyên liệu NGAY khi khai lò (không cho cancel để tránh exploit).
            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                var ing = recipe.ingredients[i];
                if (ing.item != null) inventory.RemoveItem(ing.item.itemId, ing.count);
            }

            _brewRoutine = StartCoroutine(BrewRoutine(recipe));
            return true;
        }

        private IEnumerator BrewRoutine(RecipeSO recipe)
        {
            _waitingForCapture = true;

            // Chạy thanh hỏa hầu.
            while (_elapsed < recipe.brewDuration && _capturedTime01 < 0f)
            {
                _elapsed += Time.deltaTime;
                yield return null;
            }

            // Cửa sổ "Ngưng Đan" còn mở thêm perfectWindow sau khi thanh đầy (chậm rãi một chút).
            if (_capturedTime01 < 0f)
            {
                float grace = recipe.perfectWindow;
                while (grace > 0f && _capturedTime01 < 0f)
                {
                    grace -= Time.deltaTime;
                    _elapsed += Time.deltaTime * 0.5f; // thanh chạy chậm lại để người chơi kịp bấm
                    yield return null;
                }
            }

            _waitingForCapture = false;
            _pendingResult = EvaluateBrew(recipe, _capturedTime01);
            ApplyResult(_pendingResult);

            _brewRoutine = null;
            _activeRecipe = null;
            EventBus.RaiseAlchemyCompleted(_pendingResult);
            BrewFinished?.Invoke(_pendingResult);
        }

        /// <summary>Người chơi bấm "Ngưng Đan". Ghi lại thời điểm tương đối 0..1.</summary>
        public void CaptureNow()
        {
            if (!_waitingForCapture || _activeRecipe == null) return;
            _capturedTime01 = Mathf.Clamp01(_elapsed / _activeRecipe.brewDuration);
        }

        // ------------------------------------------------------------------
        //  ĐÁNH GIÁ KẾT QUẢ
        // ------------------------------------------------------------------

        private AlchemyResult EvaluateBrew(RecipeSO recipe, float captured01)
        {
            // Nguyên liệu đã bị trừ khi khai lò, nên đánh giá bằng dược lực ĐÃ DÙNG — tính lại
            // trực tiếp từ recipe (chắc chắn đã đủ theo CanCraft lúc khai lò).
            float potency = 0f;
            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                var ing = recipe.ingredients[i];
                if (ing.item == null) continue;
                float roleBonus = ing.role == RecipeSO.IngredientRole.QuanDuoc ? 1.0f
                                : ing.role == RecipeSO.IngredientRole.ThanDuoc ? 0.6f : 0.25f;
                potency += ing.item.alchemyPotency * ing.count * roleBonus;
            }

            float fireAccuracy = captured01 < 0f
                ? 0.25f // không bấm: đan tự chín, chỉ được 25% hỏa hầu
                : Mathf.Clamp01(1f - Mathf.Abs(captured01 - perfectMoment) / Mathf.Max(0.01f, PerfectWindow01));

            float potencyRatio = recipe.requiredPotency > 0f ? potency / recipe.requiredPotency : 1f;
            float levelBonus = 1f + (alchemyLevel - 1) * 0.03f; // mỗi cấp +3% phẩm chất

            float qualityScore = Mathf.Clamp01(potencyRatio * (0.6f + 0.4f * fireAccuracy) * levelBonus);

            bool success = qualityScore >= 0.30f;
            int count = success ? recipe.outputCount : 0;
            if (qualityScore >= 0.90f) count += 1; // Cực phẩm: thêm 1 viên

            string label;
            ItemQuality outputQuality;
            if (!success) { label = "Phế đan"; outputQuality = ItemQuality.PhamPham; }
            else if (qualityScore >= 0.90f) { label = "Cực phẩm"; outputQuality = ItemQuality.ThienPham; }
            else if (qualityScore >= 0.70f) { label = "Thượng phẩm"; outputQuality = ItemQuality.HuyenPham; }
            else if (qualityScore >= 0.45f) { label = "Trung phẩm"; outputQuality = ItemQuality.BaoPham; }
            else { label = "Hạ phẩm"; outputQuality = ItemQuality.LinhPham; }

            int exp = Mathf.RoundToInt(recipe.expReward * (0.5f + qualityScore));

            // Phẩm chất của ô đan: Cực → Thiên, Thượng → Huyền, Trung → Bảo, Hạ → Linh.
            int quality;
            if (!success) quality = 0;
            else if (qualityScore >= 0.90f) quality = (int)ItemQuality.ThienPham;
            else if (qualityScore >= 0.70f) quality = (int)ItemQuality.HuyenPham;
            else if (qualityScore >= 0.45f) quality = (int)ItemQuality.BaoPham;
            else quality = (int)ItemQuality.LinhPham;

            return new AlchemyResult
            {
                Success = success,
                OutputItemId = success && recipe.output != null ? recipe.output.itemId : null,
                Count = count,
                Quality = quality,
                QualityScore = qualityScore,
                QualityLabel = label,
                ExpGained = exp,
                Message = success
                    ? $"Luyện thành {label}: {recipe.output?.displayName} ×{count}"
                    : "Lò đan nổ! Ngươi thu được một viên Phế đan và đống tro tàn.",
            };
        }

        private void ApplyResult(AlchemyResult result)
        {
            if (result.Success && !string.IsNullOrEmpty(result.OutputItemId) && result.Count > 0)
                inventory.AddItem(result.OutputItemId, result.Count, silent: true, quality: result.Quality);

            AddAlchemyExp(result.ExpGained);
            EventBus.RaiseToast(result.Message);
        }

        private void AddAlchemyExp(int exp)
        {
            alchemyExp += exp;
            int needed = ExpToNextLevel(alchemyLevel);
            while (alchemyExp >= needed)
            {
                alchemyExp -= needed;
                alchemyLevel++;
                needed = ExpToNextLevel(alchemyLevel);
                EventBus.RaiseToast($"Luyện Đan Sư thăng cấp {alchemyLevel}!");
            }
        }

        /// <summary>Công thức kinh nghiệm: 100 × level^1.6.</summary>
        public static int ExpToNextLevel(int level) => Mathf.RoundToInt(100f * Mathf.Pow(Mathf.Max(1, level), 1.6f));

        // ------------------------------------------------------------------
        //  SAVE / LOAD
        // ------------------------------------------------------------------

        public AlchemyState Capture() => new AlchemyState
        {
            Level = alchemyLevel,
            Exp = alchemyExp,
        };

        public void Restore(AlchemyState state)
        {
            if (state == null) return;
            alchemyLevel = Mathf.Max(1, state.Level);
            alchemyExp = Mathf.Max(0, state.Exp);
        }
    }

    [Serializable]
    public class AlchemyState
    {
        public int Level = 1;
        public int Exp;
    }
}
