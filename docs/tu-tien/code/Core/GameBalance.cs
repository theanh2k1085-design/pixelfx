using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// SỔ ĐĂNG KÝ DỮ LIỆU của toàn game. Một asset duy nhất nằm ở
    /// `Assets/_Project/Resources/Data/GameBalance.asset`.
    ///
    /// Chứa tham chiếu tới mọi ScriptableObject cần tra cứu theo ID lúc runtime:
    ///   - 10 RealmSO (bảng cảnh giới)
    ///   - CultivationBalance (toàn bộ công thức)
    ///   - Toàn bộ ItemSO / ManualSO / RecipeSO
    ///
    /// CÁCH DÙNG: kéo-thả asset vào field trong GameManager, hoặc để trống thì tự
    /// Resources.Load theo đường dẫn mặc định. Tra cứu bằng Dictionary dựng một lần.
    /// </summary>
    [CreateAssetMenu(fileName = "GameBalance", menuName = "Tu Tiên/Game Balance Registry", order = 99)]
    public class GameBalance : ScriptableObject
    {
        [Header("Bảng cảnh giới (10 asset, đúng thứ tự realmIndex 0..9)")]
        public RealmSO[] realms;

        [Header("Công thức cân bằng")]
        public CultivationBalance cultivation;

        [Header("Vật phẩm")]
        public ItemSO[] items;
        public ManualSO[] manuals;
        public RecipeSO[] recipes;

        [Header("Nhiệm vụ")]
        [Tooltip("Toàn bộ QuestSO. QuestManager tự nạp nếu không gán tay trong scene.")]
        public QuestSO[] quests = new QuestSO[0];

        [Header("Khởi đầu (new game)")]
        [Tooltip("Vật phẩm tân thủ.")]
        public List<ItemStack> startingItems = new List<ItemStack>();
        [Tooltip("Linh thạch khởi đầu.")]
        public int startingSpiritStones = 100;
        [Tooltip("Seed cố định cho linh căn lần đầu (0 = random theo thời gian).")]
        public int fixedRootSeed = 0;

        [Header("Cấu hình runtime")]
        [Tooltip("Mục tiêu FPS khi chiến đấu / độ kiếp.")]
        public int combatFrameRate = 60;
        [Tooltip("Mục tiêu FPS khi treo máy tĩnh tọa (tiết kiệm pin).")]
        public int idleFrameRate = 30;
        [Tooltip("Tự động chuyển 30 FPS nếu không có input này lâu (giây).")]
        public float idleAfterSeconds = 20f;

        // ----- Cache tra cứu -----
        private Dictionary<string, ItemSO> _itemById;
        private Dictionary<string, ManualSO> _manualById;
        private Dictionary<string, RecipeSO> _recipeById;
        private RealmSO[] _realmOrdered;

        public static GameBalance Instance { get; private set; }

        /// <summary>Nạp registry từ Resources nếu chưa có (gọi bởi GameManager/GameBootstrap).</summary>
        public static GameBalance LoadOrDefault(GameBalance assigned)
        {
            if (assigned != null) { Instance = assigned; return Instance; }
            Instance = Resources.Load<GameBalance>("Data/GameBalance");
            if (Instance == null)
                Debug.LogError("[GameBalance] Chưa có Resources/Data/GameBalance.asset — tạo bằng menu Chuột phải ▸ Create ▸ Tu Tiên ▸ Game Balance Registry.");
            return Instance;
        }

        public void EnsureCaches()
        {
            if (_itemById != null) return;

            _itemById = new Dictionary<string, ItemSO>(items != null ? items.Length : 0);
            if (items != null)
                for (int i = 0; i < items.Length; i++)
                    if (items[i] != null && !string.IsNullOrEmpty(items[i].itemId))
                        _itemById[items[i].itemId] = items[i];

            _manualById = new Dictionary<string, ManualSO>(manuals != null ? manuals.Length : 0);
            if (manuals != null)
                for (int i = 0; i < manuals.Length; i++)
                    if (manuals[i] != null && !string.IsNullOrEmpty(manuals[i].manualId))
                        _manualById[manuals[i].manualId] = manuals[i];

            _recipeById = new Dictionary<string, RecipeSO>(recipes != null ? recipes.Length : 0);
            if (recipes != null)
                for (int i = 0; i < recipes.Length; i++)
                    if (recipes[i] != null && !string.IsNullOrEmpty(recipes[i].recipeId))
                        _recipeById[recipes[i].recipeId] = recipes[i];

            var ordered = new List<RealmSO>(realms ?? new RealmSO[0]);
            ordered.Sort((a, b) => a.realmIndex.CompareTo(b.realmIndex));
            _realmOrdered = ordered.ToArray();
        }

        public RealmSO[] RealmsOrdered { get { EnsureCaches(); return _realmOrdered; } }

        public ItemSO GetItem(string id)
        {
            EnsureCaches();
            return !string.IsNullOrEmpty(id) && _itemById.TryGetValue(id, out var v) ? v : null;
        }

        public ManualSO GetManual(string id)
        {
            EnsureCaches();
            return !string.IsNullOrEmpty(id) && _manualById.TryGetValue(id, out var v) ? v : null;
        }

        public RecipeSO GetRecipe(string id)
        {
            EnsureCaches();
            return !string.IsNullOrEmpty(id) && _recipeById.TryGetValue(id, out var v) ? v : null;
        }

        /// <summary>Tổng số bậc trong toàn bảng (42 nếu đúng dữ liệu chuẩn).</summary>
        public int TotalStages
        {
            get
            {
                EnsureCaches();
                int total = 0;
                for (int i = 0; i < _realmOrdered.Length; i++) total += _realmOrdered[i].SubStageCount;
                return total;
            }
        }

        /// <summary>
        /// Giải mã globalStage (1..42) → (RealmSO, bậc con, chỉ số cấp bậc).
        /// Dùng chung cho CultivationManager và CharacterStats để không lệch logic.
        /// </summary>
        public RealmSO.SubStage ResolveStage(int globalStage, out RealmSO realm, out int stageInRealm)
        {
            EnsureCaches();
            realm = null;
            stageInRealm = 0;
            if (_realmOrdered == null || _realmOrdered.Length == 0) return null;

            int remaining = Mathf.Max(1, globalStage);
            for (int r = 0; r < _realmOrdered.Length; r++)
            {
                int count = _realmOrdered[r].SubStageCount;
                if (remaining <= count)
                {
                    realm = _realmOrdered[r];
                    stageInRealm = remaining - 1;
                    return _realmOrdered[r].GetSubStage(stageInRealm);
                }
                remaining -= count;
            }

            realm = _realmOrdered[_realmOrdered.Length - 1];
            stageInRealm = Mathf.Max(0, realm.SubStageCount - 1);
            return realm.GetSubStage(stageInRealm);
        }

        /// <summary>Stage đầu tiên của đại cảnh giới index `realmIndex` (1-based globalStage).</summary>
        public int FirstStageOfRealm(int realmIndex)
        {
            EnsureCaches();
            int stage = 1;
            for (int i = 0; i < _realmOrdered.Length && i < realmIndex; i++)
                stage += _realmOrdered[i].SubStageCount;
            return stage;
        }

        /// <summary>Tổng kinh nghiệm tu vi cần để đi từ stage 1 đến `globalStage` (dùng cho UI/bảng).</summary>
        public float TotalCultivationTo(int globalStage)
        {
            if (cultivation == null) return 0f;
            float sum = 0f;
            for (int s = 1; s < globalStage; s++) sum += cultivation.RequiredCultivation(s);
            return sum;
        }

#if UNITY_EDITOR
        /// <summary>Kiểm tra toàn bộ registry trong Editor (menu Tu Tiên ▸ Validate Data).</summary>
        public void ValidateAll(List<string> errors)
        {
            if (realms == null || realms.Length != 10)
                errors.Add($"GameBalance: cần ĐÚNG 10 RealmSO, hiện có {(realms == null ? 0 : realms.Length)}.");
            if (realms != null)
                for (int i = 0; i < realms.Length; i++)
                    if (realms[i] != null) errors.AddRange(realms[i].Validate());
            if (cultivation == null) errors.Add("GameBalance: chưa gán CultivationBalance.");

            EnsureCaches();
            if (items != null)
            {
                var seen = new HashSet<string>();
                for (int i = 0; i < items.Length; i++)
                {
                    if (items[i] == null) continue;
                    if (!seen.Add(items[i].itemId)) errors.Add($"Item ID trùng: {items[i].itemId}");
                }
            }
            if (recipes != null)
                for (int i = 0; i < recipes.Length; i++)
                {
                    var r = recipes[i];
                    if (r == null) continue;
                    if (r.output == null) errors.Add($"Recipe {r.recipeId}: chưa gán output.");
                    if (r.ingredients == null || r.ingredients.Count == 0) errors.Add($"Recipe {r.recipeId}: chưa có nguyên liệu.");
                }
        }
#endif
    }
}
