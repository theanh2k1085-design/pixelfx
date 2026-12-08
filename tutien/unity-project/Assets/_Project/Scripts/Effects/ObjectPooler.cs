using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// BỂ CHỨA ĐỐI TƯỢNG DÙNG CHUNG cho toàn game (đạn, phi kiếm, hiệu ứng, floating text, quái).
    ///
    /// LÝ DO TỒN TẠI: Instantiate/Destroy trên Android gây GC spike → khung hình giật.
    /// Pooler giữ các object đã huỷ trong hàng đợi và tái dùng.
    ///
    /// THIẾT KẾ:
    ///   - Key theo PREFAB (mỗi prefab có Queue riêng).
    ///   - `PooledObject` component nhớ prefab của mình để trả về đúng queue.
    ///   - Hỗ trợ "pool ấm" (prewarm) để khung hình đầu không bị spike.
    ///   - Không dùng LINQ, không thêm GameObject wrapper cho mỗi object.
    /// </summary>
    public class ObjectPooler : MonoBehaviour
    {
        /// <summary>Reset singleton khi Enter Play Mode (domain reload tắt).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSingleton() => Instance = null;

        public static ObjectPooler Instance { get; private set; }

        [System.Serializable]
        public struct PoolDefinition
        {
            public GameObject prefab;
            [Min(1)] public int prewarm;
        }

        [Header("Cấu hình pool khởi tạo")]
        [SerializeField] private PoolDefinition[] initialPools;

        [Header("Prefab theo ID (để spawn từ dữ liệu, ví dụ LootDropper)")]
        [Tooltip("Đặt tên prefab theo itemId/enemyId: 'herb_linh_thao' → prefab hiệu ứng rơi.")]
        [SerializeField] private PrefabEntry[] prefabRegistry;

        [System.Serializable]
        public struct PrefabEntry
        {
            public string key;
            public GameObject prefab;
        }

        private Dictionary<string, GameObject> _registryCache;

        [Header("Tuỳ chọn")]
        [Tooltip("Số object tối đa giữ lại mỗi prefab. Vượt thì Destroy để không phình RAM.")]
        [SerializeField] private int maxRetainedPerPrefab = 32;

        private readonly Dictionary<GameObject, Queue<GameObject>> _pools = new Dictionary<GameObject, Queue<GameObject>>(16);
        private readonly Dictionary<GameObject, Transform> _containers = new Dictionary<GameObject, Transform>(16);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            // Không DontDestroyOnLoad: mỗi scene gameplay có pool riêng, destroy theo scene.
        }

        private void Start()
        {
            // Làm ấm pool (prewarm) – cấp phát vào thời điểm load, không vào lúc combat.
            if (initialPools == null) return;
            for (int i = 0; i < initialPools.Length; i++)
            {
                var def = initialPools[i];
                if (def.prefab == null) continue;
                var q = GetOrCreateQueue(def.prefab);
                for (int n = 0; n < def.prewarm; n++)
                {
                    GameObject go = Instantiate(def.prefab, GetContainer(def.prefab));
                    go.SetActive(false);
                    q.Enqueue(go);
                }
            }
        }

        // ------------------------------------------------------------------
        //  API CHÍNH
        // ------------------------------------------------------------------

        /// <summary>Tra prefab theo ID (null nếu chưa khai báo).</summary>
        public GameObject GetPrefab(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_registryCache == null)
            {
                _registryCache = new Dictionary<string, GameObject>(prefabRegistry != null ? prefabRegistry.Length : 0);
                if (prefabRegistry != null)
                    for (int i = 0; i < prefabRegistry.Length; i++)
                        if (!string.IsNullOrEmpty(prefabRegistry[i].key) && prefabRegistry[i].prefab != null)
                            _registryCache[prefabRegistry[i].key] = prefabRegistry[i].prefab;
            }
            return _registryCache.TryGetValue(key, out var p) ? p : null;
        }

        /// <summary>Lấy một object từ pool (hoặc tạo mới). `activate = false` để cấu hình trước.</summary>
        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, bool activate = true)
        {
            if (prefab == null) return null;

            Queue<GameObject> q = GetOrCreateQueue(prefab);
            GameObject go = null;

            // Bỏ qua các object đã bị destroy từ bên ngoài (Unity null).
            while (q.Count > 0 && go == null)
                go = q.Dequeue();

            if (go == null)
            {
                go = Instantiate(prefab, GetContainer(prefab));
                var tag = go.GetComponent<PooledObject>();
                if (tag == null) tag = go.AddComponent<PooledObject>();
                tag.OriginPrefab = prefab;
            }

            Transform tr = go.transform;
            tr.SetParent(null, false);
            tr.SetPositionAndRotation(position, rotation);
            if (activate) go.SetActive(true);
            return go;
        }

        public GameObject Spawn(GameObject prefab, Vector3 position) => Spawn(prefab, position, Quaternion.identity);

        /// <summary>Trả object về pool. Tự bật/tắt component cần reset qua IPoolable.</summary>
        public void Despawn(GameObject go)
        {
            if (go == null) return;

            var tag = go.GetComponent<PooledObject>();
            if (tag == null || tag.OriginPrefab == null)
            {
                Destroy(go);
                return;
            }

            // Cho object cơ hội reset (trail, rigidbody, particle…).
            var poolable = go.GetComponent<IPoolable>();
            if (poolable != null) poolable.OnDespawn();

            Queue<GameObject> q = GetOrCreateQueue(tag.OriginPrefab);
            go.SetActive(false);
            go.transform.SetParent(GetContainer(tag.OriginPrefab), false);

            if (q.Count < maxRetainedPerPrefab) q.Enqueue(go);
            else Destroy(go);
        }

        /// <summary>Despawn sau N giây (dùng cho hiệu ứng one-shot không tự quản lý vòng đời).</summary>
        public void DespawnAfter(GameObject go, float seconds)
        {
            if (go == null) return;
            StartCoroutine(DespawnRoutine(go, seconds));
        }

        private System.Collections.IEnumerator DespawnRoutine(GameObject go, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (go != null) Despawn(go);
        }

        /// <summary>Dọn toàn bộ pool (khi đổi scene nếu bạn muốn giải phóng RAM).</summary>
        public void ClearAll()
        {
            foreach (var kv in _pools)
            {
                while (kv.Value.Count > 0)
                {
                    var go = kv.Value.Dequeue();
                    if (go != null) Destroy(go);
                }
            }
            _pools.Clear();
            _containers.Clear();
        }

        // ------------------------------------------------------------------
        //  NỘI BỘ
        // ------------------------------------------------------------------

        private Queue<GameObject> GetOrCreateQueue(GameObject prefab)
        {
            if (!_pools.TryGetValue(prefab, out var q))
            {
                q = new Queue<GameObject>(16);
                _pools[prefab] = q;
            }
            return q;
        }

        private Transform GetContainer(GameObject prefab)
        {
            if (_containers.TryGetValue(prefab, out var t) && t != null) return t;
            var go = new GameObject($"Pool_{prefab.name}");
            go.transform.SetParent(transform, false);
            _containers[prefab] = go.transform;
            return go.transform;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }

    /// <summary>Đánh dấu object thuộc pool và nhớ prefab gốc.</summary>
    public class PooledObject : MonoBehaviour
    {
        public GameObject OriginPrefab;
    }

    /// <summary>Implement trên object cần reset trạng thái khi được trả về pool.</summary>
    public interface IPoolable
    {
        void OnDespawn();
    }
}
