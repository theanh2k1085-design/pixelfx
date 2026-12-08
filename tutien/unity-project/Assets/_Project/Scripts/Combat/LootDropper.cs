using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// RƠI VẬT PHẨM KHI QUÁI CHẾT.
    ///
    /// Thiết kế:
    ///   - Nghe sự kiện EnemyKilled (một listener duy nhất trên scene "LootManager").
    ///   - Bảng rơi theo "túi đồ" (LootTableSO) hoặc danh sách inline để prototype nhanh.
    ///   - Tỷ lệ rơi theo trọng số; số lượng theo min–max.
    ///   - Linh thạch luôn rơi (một phần) để người chơi không bị "khô máu".
    ///
    /// LƯU Ý: để tránh tranh chấp khi quái bị tắt (SetActive(false)), LootDropper
    /// KHÔNG nằm trên prefab quái mà là singleton scene, nghe event toàn cục.
    /// </summary>
    public class LootDropper : MonoBehaviour
    {
        [System.Serializable]
        public struct LootEntry
        {
            public string itemId;
            [Range(0f, 1f)] public float chance;
            public int minCount;
            public int maxCount;
        }

        [Header("Cấu hình")]
        [SerializeField] private InventorySystem inventory;
        [Tooltip("Prefab hiệu ứng rơi mặc định (pixelfx FxCoinSpin). Để trống = cộng thẳng vào túi.")]
        [SerializeField] private GameObject dropFxPrefab;
        [Tooltip("Thời gian vật phẩm nằm dưới đất trước khi tự vào túi (giây).")]
        [SerializeField] private float groundLifetime = 1.2f;
        [SerializeField] private LootEntry[] commonLoot;
        [SerializeField] private int spiritStoneMin = 2;
        [SerializeField] private int spiritStoneMax = 8;
        [Tooltip("Số món tối đa rơi mỗi lần (chống nổ túi).")]
        [SerializeField] private int maxDropsPerKill = 2;

        private void OnEnable() => EventBus.EnemyKilled += OnEnemyKilled;
        private void OnDisable() => EventBus.EnemyKilled -= OnEnemyKilled;

        private void OnEnemyKilled(EnemyKilledInfo info)
        {
            if (inventory == null)
            {
                inventory = GameManager.Instance != null ? GameManager.Instance.Inventory : FindObjectOfType<InventorySystem>();
                if (inventory == null) return;
            }

            // Linh thạch: rơi theo cấp quái.
            int stones = UnityEngine.Random.Range(spiritStoneMin, spiritStoneMax + 1) + info.EnemyLevel;
            inventory.AddSpiritStones(stones);

            // Hiệu ứng rơi (nếu có prefab) tại vị trí quái — chỉ để "đã mắt", không chặn logic.
            GameObject fx = dropFxPrefab != null ? dropFxPrefab : (ObjectPooler.Instance != null ? ObjectPooler.Instance.GetPrefab("drop_fx") : null);
            if (fx != null)
            {
                var go = ObjectPooler.Instance != null
                    ? ObjectPooler.Instance.Spawn(fx, info.Position)
                    : Instantiate(fx, info.Position, Quaternion.identity);
                if (go != null && groundLifetime > 0f)
                {
                    // ObjectPooler tự gắn PooledObject lên instance nó tạo; nếu spawn thủ công
                    // (Instantiate) thì chỉ cần Destroy hẹn giờ.
                    if (ObjectPooler.Instance != null && go.GetComponent<PooledObject>() != null)
                        ObjectPooler.Instance.DespawnAfter(go, groundLifetime);
                    else
                        Destroy(go, groundLifetime);
                }
            }

            // Vật phẩm từ bảng rơi.
            if (commonLoot == null) return;
            int dropped = 0;
            for (int i = 0; i < commonLoot.Length && dropped < maxDropsPerKill; i++)
            {
                LootEntry entry = commonLoot[i];
                if (string.IsNullOrEmpty(entry.itemId)) continue;
                if (UnityEngine.Random.value > entry.chance) continue;

                int count = UnityEngine.Random.Range(Mathf.Max(1, entry.minCount), Mathf.Max(entry.minCount, entry.maxCount) + 1);
                inventory.AddItem(entry.itemId, count);
                dropped++;
            }

            // Tu vi thưởng khi giết quái.
            if (info.CultivationReward > 0 && GameManager.Instance != null && GameManager.Instance.Cultivation != null)
                GameManager.Instance.Cultivation.AddCultivation(info.CultivationReward);
        }
    }
}
