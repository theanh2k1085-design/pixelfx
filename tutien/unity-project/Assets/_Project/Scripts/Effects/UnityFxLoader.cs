using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// BỘ TẢI HIỆU ỨNG PIXELFX CHO UNITY — bản dùng AnimationCurve + SpriteRenderer.
    ///
    /// pixelfx xuất SPRITE SHEET kiểu Aseprite: 1 PNG chứa mọi frame xếp lưới
    /// + JSON có `meta.pixelfx.frameSize / frames / fps / pivot`. Script này:
    ///   1. Đọc Resources/FxIndex.json (do `tutien/tools/sync-fx.mjs` sinh ra).
    ///   2. Cắt sheet bằng Sprite.Create(rect) — không cần Sprite Editor thủ công.
    ///   3. Chạy animation bằng component `SpriteSheetPlayer` (đếm thời gian → đổi sprite),
    ///      KHÔNG dùng Animator/AnimationUtility ⇒ build Android được, không cần file .anim/.controller.
    ///
    /// CÁCH DÙNG:
    ///   GameObject fx = UnityFxLoader.SpawnFx("FxLightningStrike", pos);
    ///   → GameObject có SpriteRenderer + SpriteSheetPlayer tự chạy frame rồi tự huỷ (one-shot).
    ///
    ///   SpriteSheetPlayer loop = UnityFxLoader.InstantiateLooping("FxMagicCircleCast", pos);
    ///   → loop, gọi loop.Stop() khi cần.
    /// </summary>
    public static class UnityFxLoader
    {
        public const float PPU = 16f; // Pixels Per Unit chuẩn của dự án

        [Serializable]
        public class FxEntry
        {
            public string id;
            public string name;
            public string image;
            public float fps;
            public int frames;
            public int frameWidth;
            public int frameHeight;
            public int pivotX;
            public int pivotY;
            public bool loop;
            public int columns;
        }

        [Serializable] private class FxList { public FxEntry[] items; }

        private static Dictionary<string, FxEntry> _byName;
        private static Dictionary<string, FxEntry> _byId;
        private static readonly Dictionary<string, Sprite[]> _spriteCache = new Dictionary<string, Sprite[]>(16);
        private static bool _failed;

        // ------------------------------------------------------------------
        //  NẠP INDEX
        // ------------------------------------------------------------------

        public static bool EnsureLoaded()
        {
            if (_byName != null) return true;
            if (_failed) return false;

            var text = Resources.Load<TextAsset>("FxIndex");
            if (text == null)
            {
                Debug.LogWarning("[UnityFxLoader] Không có Resources/FxIndex.json — chạy: node tutien/tools/sync-fx.mjs");
                _failed = true;
                return false;
            }

            var list = JsonUtility.FromJson<FxList>("{\"items\":" + text.text + "}");
            if (list?.items == null) { _failed = true; return false; }

            _byName = new Dictionary<string, FxEntry>(list.items.Length);
            _byId = new Dictionary<string, FxEntry>(list.items.Length);
            for (int i = 0; i < list.items.Length; i++)
            {
                FxEntry e = list.items[i];
                if (e.image != null) e.image = e.image.Replace(".png", "");
                _byName[e.name] = e;
                if (!string.IsNullOrEmpty(e.id)) _byId[e.id] = e;
            }
            return true;
        }

        public static FxEntry GetEntry(string key)
        {
            if (!EnsureLoaded()) return null;
            if (_byName.TryGetValue(key, out var e)) return e;
            if (_byId.TryGetValue(key, out e)) return e;
            Debug.LogWarning($"[UnityFxLoader] Không tìm thấy hiệu ứng '{key}'.");
            return null;
        }

        // ------------------------------------------------------------------
        //  CẮT SPRITE
        // ------------------------------------------------------------------

        /// <summary>Cắt sprite sheet thành mảng Sprite (cache theo key).</summary>
        public static Sprite[] GetSprites(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached)) return cached;

            FxEntry e = GetEntry(key);
            if (e == null) return Array.Empty<Sprite>();

            var tex = Resources.Load<Texture2D>("Atlas/" + e.image);
            if (tex == null)
            {
                Debug.LogError($"[UnityFxLoader] Thiếu texture Resources/Atlas/{e.image}.png");
                return Array.Empty<Sprite>();
            }

            // Ép Point filter phòng khi import sai (pixel art KHÔNG được bilinear).
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            int fw = Mathf.Max(1, e.frameWidth);
            int fh = Mathf.Max(1, e.frameHeight);
            int cols = e.columns > 0 ? e.columns : Mathf.Max(1, tex.width / fw);
            int total = e.frames > 0 ? e.frames : cols * Mathf.Max(1, tex.height / fh);

            // Pivot: JSON cho pixel từ góc trên trái; Sprite.Create cần 0..1 từ dưới lên.
            float px = e.pivotX > 0 ? (float)e.pivotX / fw : 0.5f;
            float py = e.pivotY > 0 ? 1f - (float)e.pivotY / fh : 0f;
            var pivot = new Vector2(px, py);

            var frames = new Sprite[total];
            for (int i = 0; i < total; i++)
            {
                int col = i % cols;
                int row = i / cols;
                // Aseprite JSON đánh y từ TRÊN xuống; Sprite.Create đánh từ DƯỚI lên ⇒ đảo row.
                int y = tex.height - (row + 1) * fh;
                var rect = new Rect(col * fw, y, fw, fh);
                frames[i] = Sprite.Create(tex, rect, pivot, PPU, 0, SpriteMeshType.FullRect);
                frames[i].name = $"{e.name}_{i:000}";
            }

            _spriteCache[key] = frames;
            return frames;
        }

        // ------------------------------------------------------------------
        //  TẠO HIỆU ỨNG
        // ------------------------------------------------------------------

        /// <summary>
        /// Tạo GameObject hiệu ứng chạy bằng SpriteSheetPlayer (khuyên dùng).
        /// `scale` = 3 nghĩa là 1 pixel art của hiệu ứng = 3 pixel màn hình (với ref 320×180).
        /// </summary>
        public static GameObject SpawnFx(string key, Vector3 position, Transform parent = null,
                                             float scale = 3f, int sortingOrder = 40)
        {
            Sprite[] sprites = GetSprites(key);
            if (sprites.Length == 0) return null;

            FxEntry e = GetEntry(key);

            var go = new GameObject($"FX_{e.name}");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[0];
            sr.sortingOrder = sortingOrder;

            var player = go.AddComponent<SpriteSheetPlayer>();
            player.Setup(sprites, e.fps > 0f ? e.fps : 30f, e.loop, true);

            return go;
        }

        /// <summary>Tạo bản LOOP (trận pháp, kiếm khí). Trả về player để dừng bằng Stop().</summary>
        public static SpriteSheetPlayer InstantiateLooping(string key, Vector3 position, Transform parent = null,
                                                           float scale = 3f, int sortingOrder = 30)
        {
            GameObject go = SpawnFx(key, position, parent, scale, sortingOrder);
            if (go == null) return null;
            var p = go.GetComponent<SpriteSheetPlayer>();
            p.SetLooping(true);
            return p;
        }

        public static void ClearCache()
        {
            _spriteCache.Clear();
        }
    }

    /// <summary>
    /// Chạy sprite sheet theo fps cố định — thay cho Animator khi cần khởi tạo từ code.
    /// Zero-GC: không dùng coroutine (không cấp phát mỗi frame), chỉ đếm thời gian.
    /// </summary>
    public class SpriteSheetPlayer : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 30f;
        [SerializeField] private bool loop;

        private float _elapsed;
        private int _current;
        private bool _playing;

        public bool IsPlaying => _playing;
        public bool Loop => loop;

        private void Awake()
        {
            if (target == null) target = GetComponent<SpriteRenderer>();
        }

        /// <summary>Cấu hình player. Gọi ngay sau AddComponent.</summary>
        public void Setup(Sprite[] spriteFrames, float framesPerSecond, bool looping, bool autoPlay)
        {
            frames = spriteFrames;
            fps = Mathf.Max(1f, framesPerSecond);
            loop = looping;
            _current = 0;
            _elapsed = 0f;
            if (target != null && frames != null && frames.Length > 0) target.sprite = frames[0];
            _playing = autoPlay;
        }

        public void SetLooping(bool looping) => loop = looping;

        public void PlayFromStart()
        {
            _current = 0;
            _elapsed = 0f;
            _playing = true;
        }

        public void Stop()
        {
            _playing = false;
        }

        private void Update()
        {
            if (!_playing || frames == null || frames.Length == 0) return;

            _elapsed += Time.deltaTime;
            float step = 1f / fps;

            // Dùng while (không if) để đúng khi dt > 1 frame (máy lag 30 FPS vẫn không chậm animation).
            while (_elapsed >= step)
            {
                _elapsed -= step;
                _current++;

                if (_current >= frames.Length)
                {
                    if (loop)
                    {
                        _current = 0;
                    }
                    else
                    {
                        _current = frames.Length - 1;
                        _playing = false;
                        // Tự huỷ sau 0.3s để không sót GameObject (hiệu ứng one-shot).
                        Destroy(gameObject, 0.3f);
                        break;
                    }
                }
            }

            if (target != null && frames.Length > 0) target.sprite = frames[_current];
        }
    }
}
