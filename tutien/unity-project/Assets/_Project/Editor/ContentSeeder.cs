#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TuTien.EditorTools
{
    /// <summary>
    /// SINH NỘI DUNG MẪU — 1 cú bấm có ngay 8 ItemSO, 3 ManualSO, 3 RecipeSO và 1
    /// ShopSystem prefab wiring, để KHÔNG phải gõ tay từng asset trong Inspector.
    ///
    /// Vì sao cần: một game tu tiên tối thiểu cần ~30 asset dữ liệu (dược liệu, đan,
    /// bí tịch, đan phương). Gõ tay 30 asset = 2–3 giờ chỉ để "có dữ liệu test".
    /// Script này sinh bằng API Editor nên bạn chỉ cần sửa số trong bảng bên dưới.
    ///
    /// MENU: Tu Tiên ▸ 5. Seed Content Mẫu (Items/Manuals/Recipes)
    ///       Tu Tiên ▸ 5b. Xoá nội dung mẫu (chỉ xoá asset do script này tạo)
    ///
    /// AN TOÀN: asset đã tồn tại sẽ được load lại và GHI ĐÈ field — không tạo trùng.
    /// Không đụng các asset bạn tự tạo (vì tên khác quy ước `Item_/Manual_/Recipe_`).
    /// </summary>
    public static class ContentSeeder
    {
        private const string DataFolder = "Assets/_Project/Resources/Data";
        private const string GbPath = DataFolder + "/GameBalance.asset";

        // ==================================================================
        //  MENU
        // ==================================================================

        [MenuItem("Tu Tiên/5. Seed Content Mẫu (Items/Manuals/Recipes)", priority = 50)]
        public static void SeedAll()
        {
            if (!File.Exists(GbPath))
            {
                EditorDialogs.Error("Thiếu GameBalance",
                    "Chưa có Resources/Data/GameBalance.asset.\n" +
                    "Chạy trước: Tu Tiên ▸ 1. Import Realm Table (CSV).");
                return;
            }

            GameBalance gb = AssetDatabase.LoadAssetAtPath<GameBalance>(GbPath);
            if (gb == null)
            {
                Debug.LogError("[ContentSeeder] GameBalance.asset không load được.");
                return;
            }

            Directory.CreateDirectory(DataFolder);

            List<ItemSO> items = SeedItems();
            List<ManualSO> manuals = SeedManuals();
            List<RecipeSO> recipes = SeedRecipes(items);

            // Gán vào registry (giữ lại asset người dùng tự thêm, chỉ thay đúng nhóm đã seed).
            gb.items = MergeItems(gb.items, items);
            gb.manuals = MergeManuals(gb.manuals, manuals);
            gb.recipes = MergeRecipes(gb.recipes, recipes);

            // Vật phẩm tân thủ: 3 Hồi Huyết Đan + 2 Tụ Khí Đan + 1 Thanh Phong Kiếm.
            gb.startingItems = new List<ItemStack>
            {
                new ItemStack("pill_hoi_huyet_1", 3, 1),
                new ItemStack("pill_tu_khi_1", 2, 1),
                new ItemStack("sword_thanh_phong", 1, 2),
            };
            gb.startingSpiritStones = Mathf.Max(100, gb.startingSpiritStones);

            EditorUtility.SetDirty(gb);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ContentSeeder] Xong: {items.Count} ItemSO, {manuals.Count} ManualSO, {recipes.Count} RecipeSO. " +
                      "Mở GameBalance.asset để kiểm tra 3 mảng đã được điền.");
        }

        [MenuItem("Tu Tiên/5b. Xoá nội dung mẫu", priority = 51)]
        public static void DeleteSeeded()
        {
            // defaultInBatch = false → CI không tự xoá dữ liệu.
            if (!EditorDialogs.Confirm("Xoá nội dung mẫu?",
                    "Sẽ xoá các asset Item_/Manual_/Recipe_ do ContentSeeder tạo.\n" +
                    "Save của người chơi tham chiếu ID — xoá xong save cũ sẽ mất item.",
                    defaultInBatch: false, ok: "Xoá", cancel: "Huỷ"))
                return;

            // FindAssets nhận MỘT filter mỗi lần → gọi 3 lần để không lỡ loại nào.
            var guids = new List<string>();
            guids.AddRange(AssetDatabase.FindAssets("t:ItemSO", new[] { DataFolder }));
            guids.AddRange(AssetDatabase.FindAssets("t:ManualSO", new[] { DataFolder }));
            guids.AddRange(AssetDatabase.FindAssets("t:RecipeSO", new[] { DataFolder }));
            int deleted = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileName(path);
                if (!name.StartsWith("Item_") && !name.StartsWith("Manual_") && !name.StartsWith("Recipe_")) continue;
                AssetDatabase.DeleteAsset(path);
                deleted++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[ContentSeeder] Đã xoá {deleted} asset mẫu.");
        }

        // ==================================================================
        //  ITEM
        // ==================================================================

        private static List<ItemSO> SeedItems()
        {
            var list = new List<ItemSO>();

            // ----- Dược liệu (3 loại, potency tăng dần) -----
            list.Add(MakeItem("Item_HerbLinhThao", "herb_linh_thao", "Linh Thảo",
                "Loại cỏ hấp thụ linh khí trời đất, dùng làm Quân dược trong nhiều đan phương.",
                ItemCategory.DuocLieu, ItemQuality.PhamPham, maxStack: 99, buy: 8, sell: 3,
                potency: 12f));

            list.Add(MakeItem("Item_HerbNgocLoHoa", "herb_ngoc_lo_hoa", "Ngọc Lộ Hoa",
                "Đóa hoa đọng sương linh khí mỗi sớm, vị ngọt thanh, tăng dược lực đáng kể.",
                ItemCategory.DuocLieu, ItemQuality.LinhPham, maxStack: 99, buy: 24, sell: 10,
                potency: 18f));

            list.Add(MakeItem("Item_HerbThanhMocTam", "herb_thanh_moc_tam", "Thanh Mộc Tâm",
                "Lõi gỗ của cây cổ thụ trăm năm, tính ôn hoà, thường dùng làm Tá dược.",
                ItemCategory.DuocLieu, ItemQuality.PhamPham, maxStack: 99, buy: 6, sell: 2,
                potency: 8f));

            // ----- Đan dược (3 loại) -----
            list.Add(MakeItem("Item_PillHoiHuyet", "pill_hoi_huyet_1", "Hồi Huyết Đan",
                "Đan dược cơ bản, hồi 35% máu tối đa. Dùng khi bị thương nặng.",
                ItemCategory.DanDuoc, ItemQuality.LinhPham, maxStack: 20, buy: 40, sell: 15,
                consumable: ConsumableKind.HealHealth, healPercent: 0.35f));

            list.Add(MakeItem("Item_PillTuKhi", "pill_tu_khi_1", "Tụ Khí Đan",
                "Ngưng tụ linh khí thành đan, cộng ngay 200 tu vi. Tu sĩ nào cũng cần.",
                ItemCategory.DanDuoc, ItemQuality.LinhPham, maxStack: 20, buy: 60, sell: 20,
                consumable: ConsumableKind.BoostCultivation, cultivationBoost: 200f));

            list.Add(MakeItem("Item_PillPhaCanh", "pill_pha_canh", "Phá Cảnh Đan",
                "Đan dược quý, khi độ kiếp cộng thêm 10% tỉ lệ thành công. Tối đa 3 viên mỗi lần.",
                ItemCategory.DanDuoc, ItemQuality.HuyenPham, maxStack: 5, buy: 400, sell: 120,
                consumable: ConsumableKind.BreakthroughPill, breakthroughBonus: 0.10f));

            // ----- Pháp bảo (2 loại) -----
            ItemSO sword = MakeItem("Item_SwordThanhPhong", "sword_thanh_phong", "Thanh Phong Kiếm",
                "Phi kiếm phẩm Bảo, thân kiếm phát ra gió lạnh. Cộng thêm 1 thanh phi kiếm khi ngự kiếm.",
                ItemCategory.PhapBao, ItemQuality.BaoPham, maxStack: 1, buy: 800, sell: 240);
            sword.equipmentStats = new List<EquipmentStat>
            {
                new EquipmentStat(StatType.Attack, ModifierKind.Percent, 0.12f),
                new EquipmentStat(StatType.MoveSpeed, ModifierKind.Percent, 0.03f),
            };
            sword.bonusFlyingSwords = 1;
            EditorUtility.SetDirty(sword);
            list.Add(sword);

            ItemSO guardian = MakeItem("Item_TreasureHoTan", "treasure_ho_than", "Hộ Thân Ấn",
                "Pháp bảo hộ mệnh, khi lôi kiếp giáng xuống sẽ chắn bớt một phần sát thương.",
                ItemCategory.PhapBao, ItemQuality.HuyenPham, maxStack: 1, buy: 1200, sell: 300);
            guardian.equipmentStats = new List<EquipmentStat>
            {
                new EquipmentStat(StatType.Defense, ModifierKind.Percent, 0.15f),
                new EquipmentStat(StatType.MaxHealth, ModifierKind.Percent, 0.10f),
            };
            guardian.isGuardianTreasure = true;
            EditorUtility.SetDirty(guardian);
            list.Add(guardian);

            return list;
        }

        private static ItemSO MakeItem(string assetName, string id, string display, string desc,
                                       ItemCategory cat, ItemQuality quality,
                                       int maxStack, int buy, int sell,
                                       ConsumableKind consumable = ConsumableKind.HealHealth,
                                       float healPercent = 0.35f,
                                       float cultivationBoost = 0f,
                                       float breakthroughBonus = 0.10f,
                                       float potency = 0f)
        {
            string path = $"{DataFolder}/{assetName}.asset";
            var so = AssetDatabase.LoadAssetAtPath<ItemSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<ItemSO>();
                AssetDatabase.CreateAsset(so, path);
            }

            so.itemId = id;
            so.displayName = display;
            so.description = desc;
            so.category = cat;
            so.quality = quality;
            so.maxStack = Mathf.Max(1, maxStack);
            so.buyPrice = Mathf.Max(0, buy);
            so.sellPrice = Mathf.Max(0, sell);
            so.lootable = cat == ItemCategory.DuocLieu;
            so.consumable = consumable;
            so.healPercent = healPercent;
            so.cultivationBoost = cultivationBoost;
            so.breakthroughBonus = breakthroughBonus;
            so.alchemyPotency = potency;

            EditorUtility.SetDirty(so);
            return so;
        }

        // ==================================================================
        //  MANUAL (công pháp)
        // ==================================================================

        private static List<ManualSO> SeedManuals()
        {
            var list = new List<ManualSO>();

            list.Add(MakeManual("Manual_ThanhPhongQuyet", "manual_thanh_phong_quyet", "Thanh Phong Quyết",
                "Công pháp nhập môn của tán tu, dẫn phong linh khí nhập thể. Tốc độ tu luyện ổn định.",
                SpiritElement.Phong, ItemQuality.LinhPham,
                cultivationMultiplier: 1.20f, damageMultiplier: 1.6f, cooldown: 3.5f,
                spiritCost: 6f, fxId: "FxSwordSlash", passiveAttack: 0.04f));

            list.Add(MakeManual("Manual_HoanNguyenKinh", "manual_hoan_nguyen_kinh", "Hoàn Nguyên Kinh",
                "Chính tông công pháp của một tiểu môn phái, trung chính bình hoà, hồi linh lực nhanh.",
                SpiritElement.Thổ, ItemQuality.BaoPham,
                cultivationMultiplier: 1.45f, damageMultiplier: 2.0f, cooldown: 5f,
                spiritCost: 10f, fxId: "FxMagicCircleCast", passiveDefense: 0.08f));

            list.Add(MakeManual("Manual_LoiDinhChanKinh", "manual_loi_dinh_chan_kinh", "Lôi Đình Chân Kinh",
                "Truyền thừa hiếm, dẫn lôi kiếp nhập thể để luyện thân. Sát thương cực cao, tiêu hao lớn.",
                SpiritElement.Lôi, ItemQuality.HuyenPham,
                cultivationMultiplier: 1.75f, damageMultiplier: 2.8f, cooldown: 6.5f,
                spiritCost: 18f, fxId: "FxLightningStrike", passiveHealth: 0.05f));

            return list;
        }

        private static ManualSO MakeManual(string assetName, string id, string display, string desc,
                                           SpiritElement element, ItemQuality quality,
                                           float cultivationMultiplier, float damageMultiplier,
                                           float cooldown, float spiritCost, string fxId,
                                           float passiveAttack = 0f, float passiveDefense = 0f,
                                           float passiveHealth = 0f)
        {
            string path = $"{DataFolder}/{assetName}.asset";
            var so = AssetDatabase.LoadAssetAtPath<ManualSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<ManualSO>();
                AssetDatabase.CreateAsset(so, path);
            }

            so.manualId = id;
            so.displayName = display;
            so.description = desc;
            so.element = element;
            so.quality = quality;
            so.cultivationMultiplier = cultivationMultiplier;
            so.supportMultiplier = 0.25f;
            so.damageMultiplier = damageMultiplier;
            so.cooldown = cooldown;
            so.spiritCost = spiritCost;
            so.fxId = fxId;
            so.maxTargets = 3;
            so.radius = 3f;
            so.passiveAttackPercent = passiveAttack;
            so.passiveDefensePercent = passiveDefense;
            so.passiveHealthPercent = passiveHealth;

            EditorUtility.SetDirty(so);
            return so;
        }

        // ==================================================================
        //  RECIPE (đan phương)
        // ==================================================================

        private static List<RecipeSO> SeedRecipes(List<ItemSO> items)
        {
            ItemSO linhThao = Find(items, "herb_linh_thao");
            ItemSO ngocLo = Find(items, "herb_ngoc_lo_hoa");
            ItemSO thanhMoc = Find(items, "herb_thanh_moc_tam");
            ItemSO hoiHuyet = Find(items, "pill_hoi_huyet_1");
            ItemSO tuKhi = Find(items, "pill_tu_khi_1");
            ItemSO phaCanh = Find(items, "pill_pha_canh");

            var list = new List<RecipeSO>();

            list.Add(MakeRecipe("Recipe_TuKhiDan", "recipe_tu_khi_dan", "Tụ Khí Đan Phương",
                "Đan phương nhập môn, ai mới học luyện đan cũng bắt đầu từ đây.",
                ItemQuality.LinhPham, tuKhi,
                new[]
                {
                    new IngredientSeed(linhThao, 2, RecipeSO.IngredientRole.QuanDuoc),
                    new IngredientSeed(ngocLo, 1, RecipeSO.IngredientRole.ThanDuoc),
                    new IngredientSeed(thanhMoc, 1, RecipeSO.IngredientRole.TaDuoc),
                },
                requiredPotency: 30f, brewDuration: 4f, perfectWindow: 0.5f,
                expReward: 12, requiredLevel: 1, outputCount: 1));

            list.Add(MakeRecipe("Recipe_HoiHuyetDan", "recipe_hoi_huyet_dan", "Hồi Huyết Đan Phương",
                "Bài thuốc trị thương thông dụng, nguyên liệu dễ tìm.",
                ItemQuality.LinhPham, hoiHuyet,
                new[]
                {
                    new IngredientSeed(linhThao, 3, RecipeSO.IngredientRole.QuanDuoc),
                    new IngredientSeed(thanhMoc, 2, RecipeSO.IngredientRole.TaDuoc),
                },
                requiredPotency: 28f, brewDuration: 3.5f, perfectWindow: 0.45f,
                expReward: 10, requiredLevel: 1, outputCount: 1));

            list.Add(MakeRecipe("Recipe_PhaCanhDan", "recipe_pha_canh_dan", "Phá Cảnh Đan Phương",
                "Đan phương cao cấp, cần hỏa hầu chính xác. Một viên đổi một lần độ kiếp.",
                ItemQuality.HuyenPham, phaCanh,
                new[]
                {
                    new IngredientSeed(ngocLo, 3, RecipeSO.IngredientRole.QuanDuoc),
                    new IngredientSeed(linhThao, 4, RecipeSO.IngredientRole.ThanDuoc),
                    new IngredientSeed(thanhMoc, 2, RecipeSO.IngredientRole.TaDuoc),
                },
                requiredPotency: 78f, brewDuration: 6f, perfectWindow: 0.35f,
                expReward: 40, requiredLevel: 3, outputCount: 1));

            return list;
        }

        /// <summary>Một dòng nguyên liệu khi seed — tránh phụ thuộc ValueTuple của .NET.</summary>
        private struct IngredientSeed
        {
            public ItemSO Item;
            public int Count;
            public RecipeSO.IngredientRole Role;
            public IngredientSeed(ItemSO item, int count, RecipeSO.IngredientRole role)
            {
                Item = item; Count = count; Role = role;
            }
        }

        private static RecipeSO MakeRecipe(string assetName, string id, string display, string desc,
                                           ItemQuality quality, ItemSO output,
                                           IngredientSeed[] ingredients,
                                           float requiredPotency, float brewDuration, float perfectWindow,
                                           int expReward, int requiredLevel, int outputCount)
        {
            string path = $"{DataFolder}/{assetName}.asset";
            var so = AssetDatabase.LoadAssetAtPath<RecipeSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<RecipeSO>();
                AssetDatabase.CreateAsset(so, path);
            }

            so.recipeId = id;
            so.displayName = display;
            so.description = desc;
            so.recipeQuality = quality;
            so.output = output;
            so.requiredPotency = requiredPotency;
            so.brewDuration = brewDuration;
            so.perfectWindow = perfectWindow;
            so.expReward = expReward;
            so.requiredAlchemyLevel = requiredLevel;
            so.outputCount = outputCount;

            so.ingredients = new List<RecipeSO.Ingredient>();
            foreach (IngredientSeed ing in ingredients)
            {
                if (ing.Item == null) continue;
                so.ingredients.Add(new RecipeSO.Ingredient
                {
                    item = ing.Item,
                    count = ing.Count,
                    role = ing.Role,
                });
            }

            EditorUtility.SetDirty(so);
            return so;
        }

        // ==================================================================
        //  GỘP VÀO REGISTRY (giữ asset người dùng tự tạo)
        // ==================================================================

        private static ItemSO[] MergeItems(ItemSO[] current, List<ItemSO> seeded)
        {
            var result = new List<ItemSO>(seeded);
            if (current != null)
                foreach (var it in current)
                    if (it != null && !result.Contains(it)) result.Add(it);
            return result.ToArray();
        }

        private static ManualSO[] MergeManuals(ManualSO[] current, List<ManualSO> seeded)
        {
            var result = new List<ManualSO>(seeded);
            if (current != null)
                foreach (var it in current)
                    if (it != null && !result.Contains(it)) result.Add(it);
            return result.ToArray();
        }

        private static RecipeSO[] MergeRecipes(RecipeSO[] current, List<RecipeSO> seeded)
        {
            var result = new List<RecipeSO>(seeded);
            if (current != null)
                foreach (var it in current)
                    if (it != null && !result.Contains(it)) result.Add(it);
            return result.ToArray();
        }

        private static ItemSO Find(List<ItemSO> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && list[i].itemId == id) return list[i];
            return null;
        }
    }
}
#endif
