using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// ĐAN PHƯƠNG.
    ///
    /// Công thức Luyện Đan dùng 3 nhóm nguyên liệu theo thuyết "Quân – Thần – Tá":
    ///   Quân dược  (chủ dược, 1–2 loại)  → quyết định đan thành phẩm
    ///   Thần dược  (hỗ trợ, 0–2 loại)    → tăng phẩm chất
    ///   Tá dược    (dung môi, 0–1 loại)  → giảm tỉ lệ phế đan
    ///
    /// Tỉ lệ thành công và phẩm chất được tính trong AlchemySystem bằng công thức:
    ///   qualityScore = Clamp01( (Σ potency / Σ requiredPotency) × fireAccuracy × talismanBonus )
    /// </summary>
    [CreateAssetMenu(fileName = "Recipe_", menuName = "Tu Tiên/Alchemy Recipe", order = 5)]
    public class RecipeSO : ScriptableObject
    {
        [Serializable]
        public struct Ingredient
        {
            [Tooltip("ItemSO của dược liệu.")]
            public ItemSO item;
            [Min(1)] public int count;
            [Tooltip("Vai trò: Quân / Thần / Tá.")]
            public IngredientRole role;
        }

        public enum IngredientRole { QuanDuoc = 0, ThanDuoc = 1, TaDuoc = 2 }

        [Header("Nhận diện")]
        public string recipeId = "recipe_id";
        public string displayName = "Đan phương";
        [TextArea(2, 4)] public string description;
        public ItemQuality recipeQuality = ItemQuality.LinhPham;

        [Header("Nguyên liệu")]
        public List<Ingredient> ingredients = new List<Ingredient>();

        [Header("Sản phẩm")]
        [Tooltip("Đan thành phẩm.")]
        public ItemSO output;
        [Tooltip("Số lượng đan mỗi mẻ (chất lượng cao có thể ra thêm).")]
        [Min(1)] public int outputCount = 1;

        [Header("Độ khó")]
        [Tooltip("Tổng dược lực yêu cầu. Càng cao càng cần nguyên liệu tốt.")]
        [Min(1f)] public float requiredPotency = 30f;
        [Tooltip("Kinh nghiệm luyện đan nhận được mỗi mẻ.")]
        public int expReward = 10;
        [Tooltip("Thời gian lò chạy (giây) trước khi người chơi được phép Ngưng Đan.")]
        public float brewDuration = 4f;
        [Tooltip("Thời lượng vùng vàng (giây) để bấm Ngưng Đan đạt Cực phẩm.")]
        public float perfectWindow = 0.5f;
        [Tooltip("Cấp Luyện Đan Sư tối thiểu.")]
        public int requiredAlchemyLevel = 1;

        /// <summary>Tổng dược lực của nguyên liệu người chơi đang có (tính cả Quân/Thần/Tá).</summary>
        public float TotalPotency(IReadOnlyDictionary<string, int> inventoryCounts)
        {
            float sum = 0f;
            for (int i = 0; i < ingredients.Count; i++)
            {
                var ing = ingredients[i];
                if (ing.item == null) continue;
                int have = inventoryCounts != null && inventoryCounts.TryGetValue(ing.item.itemId, out int c) ? c : 0;
                int used = Mathf.Min(have, ing.count);
                float roleBonus = ing.role == IngredientRole.QuanDuoc ? 1.0f
                                : ing.role == IngredientRole.ThanDuoc ? 0.6f : 0.25f;
                sum += ing.item.alchemyPotency * used * roleBonus;
            }
            return sum;
        }

        /// <summary>Kiểm tra đủ nguyên liệu chưa.</summary>
        public bool CanCraft(IReadOnlyDictionary<string, int> inventoryCounts, out string missing)
        {
            missing = null;
            for (int i = 0; i < ingredients.Count; i++)
            {
                var ing = ingredients[i];
                if (ing.item == null) continue;
                int have = inventoryCounts != null && inventoryCounts.TryGetValue(ing.item.itemId, out int c) ? c : 0;
                if (have < ing.count)
                {
                    missing = $"{ing.item.displayName} (cần {ing.count}, có {have})";
                    return false;
                }
            }
            return true;
        }
    }
}
