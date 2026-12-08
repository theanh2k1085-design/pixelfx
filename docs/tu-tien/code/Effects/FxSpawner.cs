using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// CẦU NỐI GIỮA LOGIC GAME VÀ PIXELFX.
    ///
    /// Toàn bộ gameplay chỉ cần gọi:
    ///   FxSpawner.Instance.SpawnOneShotAt("FxLightningStrike", pos);
    ///   FxSpawner.Instance.SpawnLoopingAt("FxMagicCircleCast", pos);
    ///
    /// → Spawner tự tạo GameObject qua UnityFxLoader, tự huỷ/đếm thời gian.
    /// Có giới hạn số hiệu ứng đồng thời để chống "hiệu ứng nổ tung" trên máy yếu.
    /// </summary>
    public class FxSpawner : MonoBehaviour
    {
        /// <summary>Reset singleton khi Enter Play Mode (domain reload tắt).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSingleton() => Instance = null;

        public static FxSpawner Instance { get; private set; }

        [Header("Cấu hình")]
        [Tooltip("Số hiệu ứng one-shot tối đa chạy đồng thời. Vượt thì cái cũ nhất bị huỷ.")]
        [SerializeField] private int maxConcurrentOneShots = 12;
        [SerializeField] private float defaultScale = 3f;
        [Tooltip("Dùng ObjectPooler cho hiệu ứng one-shot (nếu có). Giảm Instantiate khi combat.")]
        [SerializeField] private bool useObjectPool = true;

        [Header("Neo hiệu ứng")]
        [Tooltip("Nếu bật, hiệu ứng one-shot sẽ bám theo transform này (nhân vật) trong lúc chạy.")]
        [SerializeField] private Transform followTarget;

        private readonly List<GameObject> _active = new List<GameObject>(16);
        private readonly Dictionary<string, SpriteSheetPlayer> _loops = new Dictionary<string, SpriteSheetPlayer>(4);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        /// <summary>Bắn hiệu ứng một lần tại vị trí. Tự huỷ theo SpriteSheetPlayer.</summary>
        public GameObject SpawnOneShotAt(string fxKey, Vector3 position, float scale = -1f)
        {
            // Nếu bật pool và có ObjectPooler, lấy từ pool trước — tránh Instantiate/Destroy
            // mỗi đòn đánh (nguồn GC chính khi combat dày).
            GameObject go = null;
            if (useObjectPool && ObjectPooler.Instance != null)
            {
                GameObject prefab = ObjectPooler.Instance.GetPrefab(fxKey);
                if (prefab != null)
                {
                    go = ObjectPooler.Instance.Spawn(prefab, position);
                    if (go != null)
                    {
                        go.transform.localScale = Vector3.one * (scale > 0f ? scale : defaultScale);
                        var player = go.GetComponent<SpriteSheetPlayer>();
                        if (player != null) player.PlayFromStart();
                        var renderer = go.GetComponent<SpriteRenderer>();
                        if (renderer != null) renderer.sortingOrder = 45;
                    }
                }
            }

            if (go == null)
                go = UnityFxLoader.SpawnFx(fxKey, position, null,
                                           scale > 0f ? scale : defaultScale, 45);
            if (go == null) return null;

            _active.Add(go);

            // Cắt bớt nếu quá tải.
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i] == null) _active.RemoveAt(i);
            }
            while (_active.Count > maxConcurrentOneShots)
            {
                var oldest = _active[0];
                _active.RemoveAt(0);
                if (oldest != null) Destroy(oldest);
            }
            return go;
        }

        /// <summary>Bật hiệu ứng LOOP tại vị trí (trận pháp, hào quang). Chỉ 1 bản cho mỗi key.</summary>
        public SpriteSheetPlayer SpawnLoopingAt(string fxKey, Vector3 position, float duration = 0f, float scale = -1f)
        {
            if (_loops.TryGetValue(fxKey, out var existing) && existing != null)
            {
                existing.transform.position = position;
                return existing;
            }

            var player = UnityFxLoader.InstantiateLooping(fxKey, position, null,
                                                          scale > 0f ? scale : defaultScale, 30);
            if (player == null) return null;
            _loops[fxKey] = player;
            player.PlayFromStart();
            return player;
        }

        public void StopLoop(string fxKey)
        {
            if (_loops.TryGetValue(fxKey, out var p))
            {
                if (p != null) Destroy(p.gameObject);
                _loops.Remove(fxKey);
            }
        }

        public void StopAllLoops()
        {
            foreach (var kv in _loops)
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            _loops.Clear();
        }

        /// <summary>Hiệu ứng gắn vào nhân vật (buff, hào quang) — cha là player.</summary>
        public GameObject SpawnOnPlayer(string fxKey, float scale = 2f)
        {
            Transform parent = followTarget != null ? followTarget : FindObjectOfType<PlayerController>()?.transform;
            if (parent == null) return null;
            return UnityFxLoader.SpawnFx(fxKey, parent.position, parent, scale, 35);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
