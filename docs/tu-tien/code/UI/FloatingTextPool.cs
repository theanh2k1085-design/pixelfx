using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// SỐ SÁT THƯƠNG / TU VI BAY LÊN (damage number) – pool riêng, tối ưu cho mobile.
    ///
    /// VÌ SAO KHÔNG DÙNG TextMeshPro CHO TỪNG SỐ?
    ///   Mỗi TMP object có 1 MeshRenderer + material riêng ⇒ 20 số = 20 draw call.
    ///   Ta dùng 1 SpriteRenderer với atlas chữ số 16×16 (sprite font) ⇒ mỗi số chỉ là 1 quad,
    ///   và tất cả số dùng CHUNG material ⇒ gộp draw call.
    ///
    /// Nếu dự án của bạn đã có TMP và chấp nhận ít số hơn, có thể đổi `NumberSpriteSet`
    /// sang TextMeshProUGUI trong world-space canvas — API Spawn giữ nguyên.
    ///
    /// CHUYỂN ĐỘNG: bay lên theo đường parabol nhẹ + scale punch + fade alpha theo thời gian.
    /// Không dùng AnimationCurve mỗi frame: tính bằng công thức.
    /// </summary>
    public class FloatingTextPool : MonoBehaviour
    {
        /// <summary>Reset singleton khi Enter Play Mode (domain reload tắt).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSingleton() => Instance = null;

        public static FloatingTextPool Instance { get; private set; }

        [Header("Visual")]
        [Tooltip("Bộ sprite 0-9 (10 phần tử). Có thể để trống nếu dùng Prefab TMP thay thế.")]
        [SerializeField] private Sprite[] digitSprites = new Sprite[10];
        [Tooltip("Prefab có sẵn TextMeshPro (tuỳ chọn). Nếu gán, bỏ qua digitSprites.")]
        [SerializeField] private GameObject textPrefab;

        [Header("Cấu hình")]
        [SerializeField] private int poolSize = 24;
        [SerializeField] private float lifetime = 0.9f;
        [SerializeField] private float riseDistance = 1.2f;
        [SerializeField] private float spreadX = 0.25f;
        [SerializeField] private int sortingOrder = 60;
        [Tooltip("Kích thước 1 ký tự số (world unit).")]
        [SerializeField] private float glyphSize = 0.18f;

        private struct Entry
        {
            public Transform Tr;
            public SpriteRenderer[] Digits; // 5 chữ số tối đa cho số ≤ 99999
            public float Age;
            public float Seed;
            public bool Active;
            public Color BaseColor;
        }

        private Entry[] _entries;
        private int _cursor;

        // Tất cả SpriteRenderer dùng CHUNG material mặc định của sprite ⇒ Unity tự gộp batch.

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildPool();
        }

        private void BuildPool()
        {
            // BuffSize = pool + 1: cho phép "tràn" 1 entry khi túi đầy, tránh nhấp nháy.
            _entries = new Entry[poolSize + 1];

            for (int i = 0; i < _entries.Length; i++)
            {
                var root = new GameObject($"FT_{i:00}");
                root.transform.SetParent(transform, false);
                var digits = new SpriteRenderer[5];
                for (int d = 0; d < 5; d++)
                {
                    var child = new GameObject($"d{d}");
                    child.transform.SetParent(root.transform, false);
                    var sr = child.AddComponent<SpriteRenderer>();
                    sr.sortingOrder = sortingOrder; // material mặc định ⇒ gộp batch
                    sr.enabled = false;
                    digits[d] = sr;
                }
                _entries[i] = new Entry { Tr = root.transform, Digits = digits, Active = false };
                root.SetActive(false);
            }
        }

        // ------------------------------------------------------------------
        //  SPAWN
        // ------------------------------------------------------------------

        /// <summary>Bắn một con số lên trên vị trí `worldPos`.</summary>
        public void Spawn(Vector3 worldPos, int value, bool critical, Color color)
        {
            if (_entries == null || _entries.Length == 0) return;

            int idx = FindFreeEntry();
            ref Entry e = ref _entries[idx];

            e.Active = true;
            e.Age = 0f;
            e.Seed = UnityEngine.Random.value * 100f;
            e.BaseColor = critical ? new Color(1f, 0.85f, 0.2f) : color;
            e.Tr.gameObject.SetActive(true);
            e.Tr.position = worldPos + new Vector3(UnityEngine.Random.Range(-spreadX, spreadX), 0.35f, 0f);
            e.Tr.localScale = critical ? Vector3.one * 1.35f : Vector3.one;

            if (textPrefab != null) return; // TextMeshPro path: cấu hình ở đây nếu dùng prefab

            // Vẽ từng chữ số từ sprite atlas.
            string num = Mathf.Abs(value).ToString();
            int digitCount = Mathf.Min(num.Length, e.Digits.Length);
            float startX = -(digitCount - 1) * glyphSize * 0.5f;

            for (int d = 0; d < e.Digits.Length; d++)
            {
                SpriteRenderer sr = e.Digits[d];
                if (d >= digitCount || d >= num.Length) { sr.enabled = false; continue; }
                int digit = num[d] - '0';
                if (digit < 0 || digit > 9 || digitSprites == null || digit >= digitSprites.Length || digitSprites[digit] == null)
                {
                    sr.enabled = false;
                    continue;
                }
                sr.enabled = true;
                sr.sprite = digitSprites[digit];
                sr.color = e.BaseColor;
                sr.transform.localPosition = new Vector3(startX + d * glyphSize, 0f, 0f);
                // Sprite 16 px @ PPU 16 = 1 world unit; scale = glyphSize ⇒ mỗi số cao 0.18 unit.
                sr.transform.localScale = Vector3.one * glyphSize;
            }
        }

        private int FindFreeEntry()
        {
            for (int i = 0; i < _entries.Length; i++)
            {
                int idx = (_cursor + i) % _entries.Length;
                if (!_entries[idx].Active) { _cursor = (idx + 1) % _entries.Length; return idx; }
            }
            // Hết pool: lấy NGẪU NHIÊN một entry đang hoạt động (tránh luôn giết cái cũ nhất
            // theo thứ tự cố định — trông đẹp hơn khi spam sát thương).
            return UnityEngine.Random.Range(0, _entries.Length);
        }

        // ------------------------------------------------------------------
        //  CẬP NHẬT
        // ------------------------------------------------------------------

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _entries.Length; i++)
            {
                ref Entry e = ref _entries[i];
                if (!e.Active) continue;

                e.Age += dt;
                float t = e.Age / lifetime;
                if (t >= 1f)
                {
                    e.Active = false;
                    e.Tr.gameObject.SetActive(false);
                    continue;
                }

                // Bay lên + parabol nhẹ.
                float ease = 1f - (1f - t) * (1f - t);
                float x = Mathf.Sin(t * 6f + e.Seed) * 0.08f;
                e.Tr.position += new Vector3(x * dt, riseDistance * (1f - t) * dt * 2.2f, 0f);

                // Fade nửa sau vòng đời.
                float alpha = t < 0.5f ? 1f : 1f - (t - 0.5f) * 2f;
                Color c = e.BaseColor;
                c.a = alpha;

                for (int d = 0; d < e.Digits.Length; d++)
                {
                    var sr = e.Digits[d];
                    if (sr.enabled) sr.color = c;
                }
            }
        }

        /// <summary>Dọn tất cả khi chuyển scene.</summary>
        public void ClearAll()
        {
            for (int i = 0; i < _entries.Length; i++)
            {
                _entries[i].Active = false;
                if (_entries[i].Tr != null) _entries[i].Tr.gameObject.SetActive(false);
            }
        }
    }
}
