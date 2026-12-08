#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TuTien.EditorTools
{
    /// <summary>
    /// SINH SCENE CHƠI ĐƯỢC BẰNG 1 CÚ BẤM.
    ///
    /// Vì sao cần: repo không thể chứa file `.unity` (phụ thuộc .meta/GUID của từng máy),
    /// nhưng dựng tay ~120 GameObject (Canvas + 9 panel + Player + quái + cổng + FX + camera)
    /// mất 4–8 giờ và dễ gán sai field. Script này dựng đúng cấu trúc đó bằng API Editor,
    /// gán reference bằng SerializedObject — chạy xong là bấm Play được.
    ///
    /// MENU: Tu Tiên ▸ 6. Tạo Scene Chơi Được (Demo)
    ///       Tu Tiên ▸ 6b. Tạo Scene Demo ở thư mục tuỳ chọn…
    ///
    /// YÊU CẦU TRƯỚC KHI CHẠY:
    ///   1. Tu Tiên ▸ 1. Import Realm Table (CSV)   → có GameBalance.asset
    ///   2. Tu Tiên ▸ 5. Seed Content Mẫu           → có ItemSO/ManualSO/RecipeSO
    ///   3. Cài package TextMeshPro (đã có khi tạo project 2D URP)
    ///
    /// KẾT QUẢ: Assets/_Project/Scenes/Demo_Cave.unity
    ///   === BOOTSTRAP ===   GameBootstrap (chỉ tạo hệ thống nào còn thiếu)
    ///   === GAME ===        GameManager + SaveManager
    ///   === SYSTEMS ===     InventorySystem, AlchemySystem, LootDropper, ShopSystem
    ///   === FX ===          FxSpawner, FloatingTextPool, ObjectPooler
    ///   Player              CharacterStats, CultivationManager, PlayerController,
    ///                       FlyingSwordController, AutoBattleController + SpriteRenderer
    ///   Main Camera         Camera + PixelPerfectCamera + CameraShaker + SimpleCameraFollow
    ///   World/Ground        Tilemap thay bằng SpriteRenderer nền lớn (không cần tile asset)
    ///   World/Herbs         ×6 HerbPickup
    ///   World/Portal        ScenePortal (trỏ về chính scene, tránh lỗi thiếu scene)
    ///   World/Enemies       ×4 EnemyAI (máu thấp, không drop để test an toàn)
    ///   Canvas_HUD          HudController + 3 thanh + 6 nút
    ///   Canvas_Panels       4 panel (Túi / Luyện đan / Cài đặt / Cửa hàng)
    ///   Canvas_Popup        Toast + OfflineReport + TribulationHud + ScreenFader
    ///   EventSystem
    /// </summary>
    public static class PlayableSceneBuilder
    {
        private const string DataFolder = "Assets/_Project/Resources/Data";
        private const string SceneFolder = "Assets/_Project/Scenes";
        private const string ScenePath = SceneFolder + "/Demo_Cave.unity";

        // Bảng màu pixel "cổ phong" dùng cho placeholder (không cần art).
        private static readonly Color ColPaper = new Color32(214, 199, 163, 255);
        private static readonly Color ColJade = new Color32(96, 178, 138, 255);
        private static readonly Color ColBlood = new Color32(176, 58, 48, 255);
        private static readonly Color ColGold = new Color32(214, 176, 74, 255);
        private static readonly Color ColAzur = new Color32(84, 132, 196, 255);
        private static readonly Color ColMist = new Color32(52, 48, 44, 255);   // nền nút phụ
        private static readonly Color ColDim = new Color32(150, 142, 128, 255); // chữ phụ (đủ tương phản)

        // ==================================================================
        //  MENU
        // ==================================================================

        [MenuItem("Tu Tiên/6. Tạo Scene Chơi Được (Demo)", priority = 60)]
        public static void BuildDefault() => Build(ScenePath);

        /// <summary>
        /// ENTRY POINT CHO DÒNG LỆNH / CI:
        ///   Unity -quit -batchmode -projectPath . -executeMethod \
        ///         TuTien.EditorTools.PlayableSceneBuilder.BuildFromCommandLine
        ///
        /// Tự làm mọi bước cần thiết theo thứ tự đúng, rồi thoát với code 0/1 để CI biết
        /// thành/bại. Không hiện hộp thoại (batchmode không có UI).
        /// </summary>
        public static void BuildFromCommandLine()
        {
            bool ok = false;
            try
            {
                ok = EnsurePlayableScene();
            }
            catch (Exception e)
            {
                Debug.LogError($"[SceneBuilder] Ngoại lệ: {e}");
            }

            Debug.Log(ok
                ? "[SceneBuilder] ✅ BuildFromCommandLine xong."
                : "[SceneBuilder] ❌ BuildFromCommandLine thất bại.");

            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>
        /// ĐẢM BẢO CÓ SCENE CHƠI ĐƯỢC — làm mọi bước theo ĐÚNG thứ tự phụ thuộc.
        ///
        /// Thứ tự này KHÔNG tuỳ tiện, nó theo chuỗi phụ thuộc dữ liệu:
        ///   CSV → RealmSO + GameBalance   (GameBalance là gốc, mọi thứ cần nó)
        ///       → ItemSO/ManualSO/RecipeSO (cần GameBalance để ghi vào registry)
        ///       → QuestSO                 (nhiệm vụ tham chiếu item/cảnh giới)
        ///       → Scene                   (scene tham chiếu tất cả ở trên)
        ///
        /// Dùng chung cho: menu 6, menu 8 (pipeline), -executeMethod, và BuildAndroid.
        /// Trả về true nếu scene tồn tại sau khi chạy.
        /// </summary>
        public static bool EnsurePlayableScene()
        {
            if (File.Exists(ScenePath))
            {
                Debug.Log($"[SceneBuilder] Scene đã có: {ScenePath}");
                AssetImportSetup.EnsureAll(markDone: false);
                return true;
            }

            // 1. Import CSV → RealmSO + GameBalance (nếu chưa có)
            GameBalance gb = AssetDatabase.LoadAssetAtPath<GameBalance>(DataFolder + "/GameBalance.asset");
            if (gb == null)
            {
                Debug.Log("[SceneBuilder] Chưa có GameBalance — chạy RealmTableImporter…");
                RealmTableImporter.Import(RealmTableImporter.DefaultCsvPath);
                AssetDatabase.Refresh();
                gb = AssetDatabase.LoadAssetAtPath<GameBalance>(DataFolder + "/GameBalance.asset");
            }

            if (gb == null)
            {
                Debug.LogError("[SceneBuilder] Không import được GameBalance từ CSV. " +
                               "Kiểm tra Assets/_Project/Resources/Data/bang-canh-gioi.csv");
                return false;
            }

            // 2. Seed vật phẩm / công pháp (nếu registry rỗng)
            if (gb.items == null || gb.items.Length == 0)
            {
                Debug.Log("[SceneBuilder] Registry rỗng — chạy ContentSeeder…");
                ContentSeeder.SeedAll();
                AssetDatabase.Refresh();
            }

            // 3. Seed nhiệm vụ (nếu chưa có)
            if (gb.quests == null || gb.quests.Length == 0)
            {
                Debug.Log("[SceneBuilder] Chưa có nhiệm vụ — chạy QuestSeeder…");
                QuestSeeder.SeedQuests();
                AssetDatabase.Refresh();
            }

            // 4. Cấu hình import (atlas readable — xem AssetImportSetup)
            AssetImportSetup.EnsureAll(markDone: true);

            // 5. Dựng scene
            Build(ScenePath);
            AssetDatabase.Refresh();

            bool ok = File.Exists(ScenePath);
            if (!ok) Debug.LogError("[SceneBuilder] Không tạo được file scene.");
            return ok;
        }

        [MenuItem("Tu Tiên/6b. Tạo Scene Demo ở thư mục tuỳ chọn…", priority = 61)]
        public static void BuildCustom()
        {
            string dir = EditorUtility.OpenFolderPanel("Chọn thư mục lưu scene", "Assets/_Project", "Scenes");
            if (string.IsNullOrEmpty(dir)) return;

            // Đổi đường dẫn tuyệt đối về tương đối trong Assets.
            if (dir.StartsWith(Application.dataPath))
                dir = "Assets" + dir.Substring(Application.dataPath.Length);

            // Unity KHÔNG lưu được scene ngoài thư mục Assets — chặn sớm thay vì lỗi giữa chừng.
            if (!dir.StartsWith("Assets"))
            {
                EditorDialogs.Error("Sai thư mục",
                    "Scene phải nằm trong thư mục Assets của project.\nBạn đã chọn:\n" + dir);
                return;
            }

            Build(dir + "/Demo_Cave.unity");
        }

        // ==================================================================
        //  CHUẨN BỊ: LAYER + THƯ MỤC
        // ==================================================================

        /// <summary>
        /// Tên các layer game cần. Trùng khớp với 06-toi-uu-android.md §5.1.11:
        ///   6 Ground · 7 Player · 8 Enemy · 9 EnemyProjectile · 10 Sword · 11 Interactable
        ///
        /// VÌ SAO PHẢI TẠO: `LayerMask.NameToLayer("Enemy")` trả về -1 khi layer chưa được khai báo.
        /// Gán `gameObject.layer = -1` sẽ ném lỗi và toàn bộ OverlapCircle (kiếm bay, nút tương tác)
        /// không bao giờ tìm thấy mục tiêu — game "chạy mà không có gì xảy ra", cực khó debug.
        /// </summary>
        private static readonly string[] RequiredLayers =
        {
            "Ground", "Player", "Enemy", "EnemyProjectile", "Sword", "Interactable",
        };

        /// <summary>Ghi layer còn thiếu vào ProjectSettings/TagManager.asset.</summary>
        private static void EnsureLayers()
        {
            var tagManager = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null) { Debug.LogWarning("[SceneBuilder] Không đọc được TagManager.layers."); return; }

            var existing = new HashSet<string>();
            for (int i = 0; i < layers.arraySize; i++)
            {
                string value = layers.GetArrayElementAtIndex(i).stringValue;
                if (!string.IsNullOrEmpty(value)) existing.Add(value);
            }

            int created = 0;
            foreach (string need in RequiredLayers)
            {
                if (existing.Contains(need)) continue;

                // 0–7 là layer builtin (Default/TransparentFX/.../UI) — chỉ dùng slot 8..31.
                for (int i = 8; i < layers.arraySize; i++)
                {
                    SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                    if (!string.IsNullOrEmpty(slot.stringValue)) continue;

                    slot.stringValue = need;
                    existing.Add(need);
                    created++;
                    Debug.Log($"[SceneBuilder] Đã tạo layer {i}: {need}");
                    break;
                }
            }

            if (created > 0)
            {
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>Tạo thư mục trong Assets (AssetDatabase.CreateFolder, không phải Directory).</summary>
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string[] parts = path.Split('/');
            string current = parts[0];                  // "Assets"
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        // ==================================================================
        //  BUILD
        // ==================================================================

        public static void Build(string scenePath)
        {
            // ---- 0. Kiểm tra dữ liệu ----
            GameBalance gb = AssetDatabase.LoadAssetAtPath<GameBalance>(DataFolder + "/GameBalance.asset");
            if (gb == null)
            {
                // Dùng EditorDialogs (không phải DisplayDialog) — khi chạy batchmode/CI
                // hộp thoại không có ai bấm sẽ trả về ngay và build fail mà không rõ lý do.
                EditorDialogs.Error("Thiếu GameBalance",
                    "Chưa có Resources/Data/GameBalance.asset.\n\n" +
                    "Chạy trước:\n  Tu Tiên ▸ 1. Import Realm Table (CSV)\n  Tu Tiên ▸ 5. Seed Content Mẫu");
                return;
            }
            if (gb.realms == null || gb.realms.Length < 10)
            {
                EditorDialogs.Error("Bảng cảnh giới chưa đủ",
                    $"GameBalance chỉ có {(gb.realms == null ? 0 : gb.realms.Length)}/10 RealmSO.\n" +
                    "Chạy lại: Tu Tiên ▸ 1. Import Realm Table (CSV)");
                return;
            }
            if (gb.items == null || gb.items.Length == 0)
                Debug.LogWarning("[SceneBuilder] GameBalance.items rỗng — panel túi đồ/đan sẽ trống. " +
                                 "Chạy Tu Tiên ▸ 5. Seed Content Mẫu để có dữ liệu.");

            // ---- 1. Chuẩn bị project (layer + thư mục) ----
            EnsureLayers();
            EnsureFolder(SceneFolder);
            EnsureFolder("Assets/_Project/Prefabs");
            EnsureFolder("Assets/_Project/Art/Generated");

            // ---- 2. Scene mới ----
            bool dirty = EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            if (!dirty) return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- 3. Dựng theo thứ tự phụ thuộc ----
            var env = BuildEnvironment();                    // camera + nền + ánh sáng
            var player = BuildPlayer();
            var systems = BuildSystems(gb);                  // GameManager/Save/Inventory/Alchemy/Shop/FX
            BuildTribulationDirector();                      // nơi gán FX + CameraShaker cho độ kiếp
            BuildEnemies();
            BuildWorldInteractables();
            var ui = BuildUI(systems);                       // Canvas + tất cả panel
            BuildBootstrap(gb);

            // ---- 4. Nối tham chiếu (SerializedObject) ----
            WirePlayer(player, ui, systems);
            WireCamera(env.Camera, player.transform);
            WireShop(systems, gb);
            WireLoot(systems, gb);

            // ---- 5. Lưu ----
            EditorSceneManager.MarkSceneDirty(scene);
            bool ok = EditorSceneManager.SaveScene(scene, scenePath);
            if (!ok)
            {
                Debug.LogError($"[SceneBuilder] Không lưu được scene tại {scenePath}");
                return;
            }

            AddToBuildSettings(scenePath);

            Debug.Log($"[SceneBuilder] ✅ Đã tạo {scenePath}\n" +
                      "  • Bấm Play để chơi thử ngay (Editor).\n" +
                      "  • Build APK: File ▸ Build Settings ▸ Build.\n" +
                      $"  • Đã thêm scene vào Scenes In Build (tổng {SceneManager.sceneCountInBuildSettings}).\n" +
                      "  • Quái trong demo máu thấp và tắt rơi đồ — an toàn để test.\n" +
                      "  • Đổi sang sprite thật: thay SpriteRenderer của Player/Enemy (PPU 16, Point filter).");

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(scenePath);
        }

        // ==================================================================
        //  MÔI TRƯỜNG: CAMERA + NỀN
        // ==================================================================

        private struct EnvRefs
        {
            public Camera Camera;
        }

        private static EnvRefs BuildEnvironment()
        {
            // ----- Main Camera -----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            // PORTRAIT 180×320 @ PPU 16 ⇒ cao 320/16 = 20 world unit ⇒ orthoSize = 20/2 = 10.
            // (Nếu cài 2D Pixel Perfect, component tự chỉnh lại theo refResolution bên dưới.)
            cam.orthographicSize = 10f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(20, 18, 16, 255);
            cam.nearClipPlane = -50f;
            cam.farClipPlane = 50f;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraShaker>();

            // Pixel Perfect Camera (package 2D Pixel Perfect). Không có package thì bỏ qua.
            TryAddPixelPerfect(camGo);

            // Ánh sáng ambient: đặt trong scene bằng RenderSettings (không cần Light2D).
            RenderSettings.ambientLight = new Color(0.42f, 0.40f, 0.38f);

            // ----- Nền "động phủ" bằng 3 sprite lớn (không cần Tilemap asset) -----
            var worldRoot = new GameObject("World").transform;

            var floor = new GameObject("Ground");
            floor.transform.SetParent(worldRoot);
            var floorSr = floor.AddComponent<SpriteRenderer>();
            floorSr.sprite = MakeSquareSprite("g_floor", new Color32(46, 42, 38, 255));
            // Sprite 16×16 @ PPU 16 = 1 unit ⇒ scale (40, 24) phủ kín sân.
            floor.transform.localScale = new Vector3(40f, 24f, 1f);
            floorSr.sortingOrder = -20;

            // Vài "tảng đá" tạo cảm giác không gian (chỉ để nhìn, không collider).
            for (int i = 0; i < 8; i++)
            {
                var rock = new GameObject($"Decor_Rock_{i}");
                rock.transform.SetParent(worldRoot);
                var sr = rock.AddComponent<SpriteRenderer>();
                sr.sprite = MakeSquareSprite($"g_rock_{i}", new Color32(34, 30, 27, 255));
                sr.sortingOrder = -15;
                rock.transform.position = new Vector3(
                    UnityEngine.Random.Range(-16f, 16f),
                    UnityEngine.Random.Range(-9f, 9f), 0f);
                rock.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.8f, 2.4f);
            }

            // Viền tường: 4 thanh chặn để người chơi không đi ra ngoài khung hình.
            var walls = new GameObject("Walls");
            walls.transform.SetParent(worldRoot);
            CreateWall(walls.transform, new Vector2(0f, 12.5f), new Vector2(40f, 1f));   // trên
            CreateWall(walls.transform, new Vector2(0f, -12.5f), new Vector2(40f, 1f));  // dưới
            CreateWall(walls.transform, new Vector2(-20.5f, 0f), new Vector2(1f, 24f));  // trái
            CreateWall(walls.transform, new Vector2(20.5f, 0f), new Vector2(1f, 24f));   // phải

            return new EnvRefs { Camera = cam };
        }

        private static void CreateWall(Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Wall");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            go.layer = LayerMask.NameToLayer("Ground");
        }

        private static void TryAddPixelPerfect(GameObject camGo)
        {
            // Reflection vì package 2D Pixel Perfect là TUỲ CHỌN — nếu project không cài thì
            // vẫn phải biên dịch được (không thể viết `using UnityEngine.U2D;` trực tiếp).
            //
            // KHÔNG dùng Type.GetType("..., Unity.2D.PixelPerfect") vì tên assembly đổi theo
            // phiên bản package (Unity.2D.PixelPerfect / Unity.2D.PixelPerfect.Runtime /
            // Unity.2D.PixelPerfect.Editor…). Quét toàn bộ assembly đang nạp là cách bền nhất.
            Type t = FindTypeByName("UnityEngine.U2D.PixelPerfectCamera");
            if (t == null)
            {
                Debug.Log("[SceneBuilder] Không thấy package 2D Pixel Perfect — bỏ qua " +
                          "(cài bằng Package Manager nếu muốn pixel sắc nét: Window ▸ Package Manager ▸ Unity Registry).");
                return;
            }

            var comp = camGo.AddComponent(t);
            SetField(comp, "m_AssetsPPU", 16);
            SetField(comp, "m_RefResolutionX", 180);    // portrait: rộng 180 px
            SetField(comp, "m_RefResolutionY", 320);    //          cao  320 px
            SetField(comp, "m_UpscaleRT", false);
            SetField(comp, "m_PixelSnapping", true);
            SetField(comp, "m_CropFrameX", false);
            SetField(comp, "m_CropFrameY", false);
            SetField(comp, "m_StretchFill", false);
        }

        /// <summary>Tìm Type theo tên đầy đủ trong mọi assembly đã nạp (null nếu không có).</summary>
        private static Type FindTypeByName(string fullName)
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type found = assemblies[i].GetType(fullName, false);
                if (found != null) return found;
            }
            return null;
        }

        // ==================================================================
        //  PLAYER
        // ==================================================================

        private static GameObject BuildPlayer()
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = Vector3.zero;
            player.layer = LayerMask.NameToLayer("Player");

            // Sprite placeholder 16×24 (đúng quy chuẩn nhân vật của tài liệu).
            var sr = player.AddComponent<SpriteRenderer>();
            sr.sprite = MakeCharacterSprite();
            sr.sortingOrder = 20;
            sr.color = Color.white;

            var rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = player.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.55f, 0.9f);
            col.offset = new Vector2(0f, -0.05f);

            var stats = player.AddComponent<CharacterStats>();
            player.AddComponent<CultivationManager>();
            player.AddComponent<PlayerController>();
            player.AddComponent<FlyingSwordController>();
            player.AddComponent<AutoBattleController>();

            SetField(stats, "isPlayer", true);
            return player;
        }

        // ==================================================================
        //  HỆ THỐNG
        // ==================================================================

        private struct SystemRefs
        {
            public GameManager GameManager;
            public SaveManager SaveManager;
            public InventorySystem Inventory;
            public AlchemySystem Alchemy;
            public ShopSystem Shop;
            public LootDropper Loot;
            public QuestManager Quests;
            public FxSpawner Fx;
            public ObjectPooler Pooler;
            public FloatingTextPool Floating;
            public PlayerStatusEffects Status;
        }

        private static SystemRefs BuildSystems(GameBalance gb)
        {
            var refs = new SystemRefs();

            // ----- === GAME === (GameManager + SaveManager) -----
            var game = new GameObject("=== GAME ===");
            var save = game.AddComponent<SaveManager>();
            var gm = game.AddComponent<GameManager>();   // GameManager tự tìm SaveManager cùng object
            refs.SaveManager = save;
            refs.GameManager = gm;

            // ----- === SYSTEMS === -----
            var sys = new GameObject("=== SYSTEMS ===");
            var inv = sys.AddComponent<InventorySystem>();
            var alc = sys.AddComponent<AlchemySystem>();
            var shop = sys.AddComponent<ShopSystem>();
            var loot = sys.AddComponent<LootDropper>();
            var quests = sys.AddComponent<QuestManager>();
            refs.Quests = quests;
            refs.Inventory = inv;
            refs.Alchemy = alc;
            refs.Shop = shop;
            refs.Loot = loot;

            SetField(inv, "balance", gb);
            SetField(alc, "balance", gb);
            SetField(shop, "balance", gb);
            SetField(shop, "inventory", inv);
            SetField(loot, "inventory", inv);
            SetField(quests, "inventory", inv);

            // PlayerStatusEffects: singleton, tự tạo cùng object cho gọn.
            refs.Status = PlayerStatusEffects.EnsureExists();

            // ----- === FX === -----
            var fxRoot = new GameObject("=== FX ===");
            refs.Fx = fxRoot.AddComponent<FxSpawner>();
            refs.Floating = fxRoot.AddComponent<FloatingTextPool>();
            refs.Pooler = fxRoot.AddComponent<ObjectPooler>();

            return refs;
        }

        private static void WireLoot(SystemRefs sys, GameBalance gb)
        {
            if (sys.Loot == null) return;

            // Bảng rơi an toàn: chỉ dược liệu cơ bản, tỉ lệ thấp.
            var entries = new List<LootDropper.LootEntry>();
            for (int i = 0; i < (gb.items != null ? gb.items.Length : 0); i++)
            {
                ItemSO item = gb.items[i];
                if (item == null || item.category != ItemCategory.DuocLieu) continue;
                entries.Add(new LootDropper.LootEntry
                {
                    itemId = item.itemId,
                    chance = 0.35f,
                    minCount = 1,
                    maxCount = 2,
                });
            }

            var so = new SerializedObject(sys.Loot);
            SerializedProperty arr = so.FindProperty("commonLoot");
            if (arr != null)
            {
                arr.arraySize = entries.Count;
                for (int i = 0; i < entries.Count; i++)
                {
                    SerializedProperty e = arr.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("itemId").stringValue = entries[i].itemId;
                    e.FindPropertyRelative("chance").floatValue = entries[i].chance;
                    e.FindPropertyRelative("minCount").intValue = entries[i].minCount;
                    e.FindPropertyRelative("maxCount").intValue = entries[i].maxCount;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void WireShop(SystemRefs sys, GameBalance gb)
        {
            if (sys.Shop == null || gb.items == null) return;

            // Shop demo: bán mọi ItemSO có buyPrice > 0 (tối đa 8 món để panel không tràn).
            var picks = new List<ItemSO>();
            for (int i = 0; i < gb.items.Length && picks.Count < 8; i++)
                if (gb.items[i] != null && gb.items[i].buyPrice > 0) picks.Add(gb.items[i]);

            var so = new SerializedObject(sys.Shop);
            SerializedProperty arr = so.FindProperty("entries");
            if (arr == null) return;

            arr.arraySize = picks.Count;
            for (int i = 0; i < picks.Count; i++)
            {
                SerializedProperty e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("item").objectReferenceValue = picks[i];
                e.FindPropertyRelative("basePrice").intValue = Mathf.Max(1, picks[i].buyPrice);
                // Bí tịch/pháp bảo: chỉ bán 1 lần; đan/dược liệu: vô hạn.
                e.FindPropertyRelative("stockLimit").intValue =
                    (picks[i].category == ItemCategory.PhapBao || picks[i].category == ItemCategory.BiTich) ? 1 : -1;
                e.FindPropertyRelative("inflationPerPurchase").floatValue = 0.02f;
                e.FindPropertyRelative("requiredAlchemyLevel").intValue = 0;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ==================================================================
        //  ĐẠO TRƯỜNG LÔI KIẾP
        // ==================================================================

        /// <summary>
        /// TribulationStateMachine tìm FX bằng FindObjectOfType nếu không được gán tay,
        /// nên ta tạo sẵn 1 object "TribulationDirector" và gán đủ 3 thứ:
        ///   • stormCloudFx  → SpriteRenderer mây kiếp (ẩn, hiện khi CloudGathering)
        ///   • cameraShaker  → CameraShaker trên Main Camera
        ///   • globalLight2D → để trống (URP tuỳ chọn; script tự dùng reflection)
        /// Không có AudioSource tiếng sấm ⇒ để trống, script tự bỏ qua (không lỗi).
        /// </summary>
        private static void BuildTribulationDirector()
        {
            var go = new GameObject("TribulationDirector");
            var machine = go.AddComponent<TribulationStateMachine>();

            var cloud = new GameObject("StormCloud");
            cloud.transform.SetParent(go.transform);
            cloud.transform.position = new Vector3(0f, 4.5f, 0f);
            var sr = cloud.AddComponent<SpriteRenderer>();
            sr.sprite = MakeSquareSprite("g_cloud", new Color32(64, 40, 78, 235), 64, 24);
            sr.sortingOrder = 40;
            sr.enabled = false;   // TribulationStateMachine tự bật/tắt

            SetField(machine, "stormCloudFx", sr);

            var cam = Camera.main;
            if (cam != null)
            {
                var shaker = cam.GetComponent<CameraShaker>();
                if (shaker == null) shaker = cam.gameObject.AddComponent<CameraShaker>();
                SetField(machine, "cameraShaker", shaker);
            }
        }

        // ==================================================================
        //  QUÁI
        // ==================================================================

        private static void BuildEnemies()
        {
            var root = new GameObject("Enemies").transform;

            var wolfSprite = MakeCharacterSprite(new Color32(150, 96, 74, 255), 20, 18);

            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject($"Enemy_YeuThuLang_{i}");
                go.transform.SetParent(root);
                go.transform.position = new Vector3(-8f + i * 5.2f, 4.5f - (i % 2) * 7f, 0f);
                go.layer = LayerMask.NameToLayer("Enemy");   // để FlyingSword/AutoBattle quét đúng

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = wolfSprite;
                sr.sortingOrder = 18;

                var rb = go.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.freezeRotation = true;

                var col = go.AddComponent<CapsuleCollider2D>();
                col.size = new Vector2(0.6f, 0.7f);

                var stats = go.AddComponent<CharacterStats>();
                var ai = go.AddComponent<EnemyAI>();

                // Quái demo rất yếu: người chơi mới thử không chết ngay.
                SetField(stats, "isPlayer", false);
                SetField(stats, "baseHealth", 40f);
                SetField(stats, "baseAttack", 4f);
                SetField(stats, "baseDefense", 0f);
                SetField(stats, "globalStage", 1);
                SetField(ai, "damage", 4f);
                SetField(ai, "cultivationReward", 6L);
                SetField(ai, "detectRadius", 4.5f);
                SetField(ai, "moveSpeed", 1.1f);
                SetField(ai, "chaseSpeed", 1.6f);
                SetField(ai, "enemyId", "yeu_thu_lang");

            }
        }

        // ==================================================================
        //  CỔNG + LINH THẢO
        // ==================================================================

        private static void BuildWorldInteractables()
        {
            var root = new GameObject("World_Interactables").transform;

            // ----- Cổng: trỏ về CHÍNH scene này để không lỗi thiếu scene -----
            var portalGo = new GameObject("Portal");
            portalGo.transform.SetParent(root);
            portalGo.transform.position = new Vector3(0f, -8f, 0f);
            var psr = portalGo.AddComponent<SpriteRenderer>();
            psr.sprite = MakeSquareSprite("g_portal", new Color32(92, 76, 148, 255), 32, 48);
            psr.sortingOrder = 6;
            var pcol = portalGo.AddComponent<BoxCollider2D>();
            pcol.isTrigger = true;
            pcol.size = new Vector2(1.4f, 2f);
            portalGo.layer = LayerMask.NameToLayer("Interactable");

            var portal = portalGo.AddComponent<ScenePortal>();
            SetField(portal, "targetSceneName", "Demo_Cave");
            SetField(portal, "prompt", "Tiến vào bí cảnh (demo)");
            SetField(portal, "requiredGlobalStage", 0);

            // ----- 6 bụi linh thảo -----
            var herbSprite = MakeSquareSprite("g_herb", new Color32(96, 178, 120, 255), 10, 12);
            Vector2[] spots =
            {
                new Vector2(-6f, -3f), new Vector2(7f, -5f), new Vector2(-10f, 6f),
                new Vector2(11f, 3f), new Vector2(2f, -9f), new Vector2(-3f, 8f),
            };

            for (int i = 0; i < spots.Length; i++)
            {
                var go = new GameObject($"Herb_{i}");
                go.transform.SetParent(root);
                go.transform.position = spots[i];

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = herbSprite;
                sr.sortingOrder = 10;

                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.55f;
                go.layer = LayerMask.NameToLayer("Interactable");

                var herb = go.AddComponent<HerbPickup>();
                SetField(herb, "itemId", "herb_linh_thao");
                SetField(herb, "minCount", 1);
                SetField(herb, "maxCount", 2);
                SetField(herb, "respawnSeconds", 60f);
            }
        }

        // ==================================================================
        //  UI — Canvas + toàn bộ panel
        // ==================================================================

        private struct UIRefs
        {
            public Canvas HudCanvas;
            public HudController Hud;
            public VirtualJoystick Joystick;
            public InventoryPanelUI InventoryPanel;
            public AlchemyPanelUI AlchemyPanel;
            public SettingsPanelUI SettingsPanel;
            public ShopPanelUI ShopPanel;
            public QuestPanelUI QuestPanel;
            public ToastUI Toast;
            public ScreenFader Fader;
            public GameObject MeditateButton;
            public GameObject InteractButton;
        }

        private static UIRefs BuildUI(SystemRefs sys)
        {
            var ui = new UIRefs();

            // ----- EventSystem (cần cho Button/Slider/Toggle) -----
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            // ----- Canvas HUD -----
            var hudGo = MakeCanvas("Canvas_HUD", 10, out ui.HudCanvas);
            var hudSafe = MakeSafeArea(hudGo.transform);

            var hud = hudGo.AddComponent<HudController>();
            ui.Hud = hud;

            // 3 thanh ở góc trên trái (dạng thanh ngang đơn giản).
            Image hpFill = MakeBar(hudSafe, "Bar_Health", new Vector2(0f, 1f), new Vector2(0f, 1f),
                                   new Vector2(24f, -24f), new Vector2(360f, 26f), ColBlood, out TMP_Text hpText);
            Image spFill = MakeBar(hudSafe, "Bar_Spirit", new Vector2(0f, 1f), new Vector2(0f, 1f),
                                   new Vector2(24f, -58f), new Vector2(360f, 20f), ColAzur, out TMP_Text spText);
            Image cvFill = MakeBar(hudSafe, "Bar_Cultivation", new Vector2(0f, 1f), new Vector2(0f, 1f),
                                   new Vector2(24f, -86f), new Vector2(360f, 20f), ColGold, out TMP_Text cvText);

            TMP_Text rateText = MakeText(hudSafe, "Txt_Rate", "0.0 tu vi/giây",
                                         new Vector2(0f, 1f), new Vector2(0f, 1f),
                                         new Vector2(24f, -114f), new Vector2(360f, 28f), 22, TextAlignmentOptions.Left, ColJade);

            TMP_Text realmText = MakeText(hudSafe, "Txt_Realm", "Phàm Nhân",
                                          new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                          new Vector2(0f, -30f), new Vector2(420f, 40f), 34, TextAlignmentOptions.Center, ColPaper);
            TMP_Text stageText = MakeText(hudSafe, "Txt_Stage", "Bậc 1",
                                          new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                          new Vector2(0f, -66f), new Vector2(420f, 30f), 22, TextAlignmentOptions.Center, ColDim);

            // ----- Joystick (nửa trái dưới) -----
            ui.Joystick = MakeJoystick(hudSafe);

            // ----- Cụm nút phải (neo góc dưới-phải, pivot (1,0) ⇒ pos là khoảng cách từ mép) -----
            Vector2 br = new Vector2(1f, 0f);
            Button breakthroughBtn = MakeButton(hudSafe, "Btn_Breakthrough", "ĐỘT PHÁ",
                br, br, new Vector2(-40f, 250f), new Vector2(240f, 76f), ColGold, new Vector2(1f, 0f));
            CanvasGroup breakthroughCg = breakthroughBtn.gameObject.AddComponent<CanvasGroup>();

            Button autoBtn = MakeButton(hudSafe, "Btn_AutoBattle", "Treo Máy: TẮT",
                br, br, new Vector2(-40f, 168f), new Vector2(240f, 64f), ColJade, new Vector2(1f, 0f));
            TMP_Text autoLabel = autoBtn.GetComponentInChildren<TMP_Text>();

            // Hàng nút chức năng: 4 nút × 112 px + 8 px khoảng cách, canh từ mép phải.
            //   hàng dưới (y=34): TÚI ĐỒ / LUYỆN ĐAN / NHIỆM VỤ / CỬA HÀNG
            //   góc trên  (y=96): CÀI ĐẶT
            Button invBtn = MakeButton(hudSafe, "Btn_Inventory", "TÚI ĐỒ",
                br, br, new Vector2(-40f, 34f), new Vector2(112f, 52f), ColPaper, new Vector2(1f, 0f));
            Button alcBtn = MakeButton(hudSafe, "Btn_Alchemy", "LUYỆN ĐAN",
                br, br, new Vector2(-160f, 34f), new Vector2(112f, 52f), ColPaper, new Vector2(1f, 0f));
            Button questBtn = MakeButton(hudSafe, "Btn_Quest", "NHIỆM VỤ",
                br, br, new Vector2(-280f, 34f), new Vector2(112f, 52f), ColGold, new Vector2(1f, 0f));
            Button shopBtn = MakeButton(hudSafe, "Btn_Shop", "CỬA HÀNG",
                br, br, new Vector2(-400f, 34f), new Vector2(112f, 52f), ColPaper, new Vector2(1f, 0f));
            Button setBtn = MakeButton(hudSafe, "Btn_Settings", "CÀI ĐẶT",
                br, br, new Vector2(-40f, 96f), new Vector2(112f, 52f), ColMist, new Vector2(1f, 0f));

            // Tracker nhiệm vụ: góc phải TRÊN, dưới cụm cảnh giới.
            TMP_Text questTracker = MakeText(hudSafe, "Txt_QuestTracker", "",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -108f),
                new Vector2(520f, 160f), 20, TextAlignmentOptions.TopRight, ColJade);

            // Nút Tĩnh Tọa + Tương Tác: neo đáy-giữa, pivot (0.5,0) ⇒ pos.y = cách đáy.
            Vector2 bc = new Vector2(0.5f, 0f);
            ui.MeditateButton = MakeButton(hudSafe, "Btn_Meditate", "TĨNH TỌA",
                bc, bc, new Vector2(0f, 70f), new Vector2(200f, 64f), ColGold, bc).gameObject;
            ui.InteractButton = MakeButton(hudSafe, "Btn_Interact", "TƯƠNG TÁC",
                bc, bc, new Vector2(0f, 146f), new Vector2(200f, 64f), ColJade, bc).gameObject;
            ui.MeditateButton.SetActive(false);
            ui.InteractButton.SetActive(false);

            // ----- Panel Túi đồ -----
            var invPanelGo = MakeCanvas("Canvas_Inventory", 20, out _);
            ui.InventoryPanel = BuildInventoryPanel(invPanelGo, sys.Inventory);

            // ----- Panel Luyện đan -----
            var alcPanelGo = MakeCanvas("Canvas_Alchemy", 21, out _);
            ui.AlchemyPanel = BuildAlchemyPanel(alcPanelGo, sys.Alchemy);

            // ----- Panel Cài đặt -----
            var setPanelGo = MakeCanvas("Canvas_Settings", 22, out _);
            ui.SettingsPanel = BuildSettingsPanel(setPanelGo);   // trả về SettingsPanelUI — gán đúng kiểu

            // ----- Panel Cửa hàng -----
            var shopPanelGo = MakeCanvas("Canvas_Shop", 23, out _);
            ui.ShopPanel = BuildShopPanel(shopPanelGo, sys.Shop);

            // ----- Panel Nhiệm vụ (Canvas riêng, sorting 24 — trên Cửa hàng) -----
            var questPanelGo = MakeCanvas("Canvas_Quest", 24, out _);
            ui.QuestPanel = BuildQuestPanel(questPanelGo, questTracker);

            // ----- Canvas Popup: Toast + Offline + Tribulation + Fader -----
            var popupGo = MakeCanvas("Canvas_Popup", 40, out _);
            var popupSafe = MakeSafeArea(popupGo.transform);

            var toastGo = new GameObject("Panel_Toast");
            toastGo.transform.SetParent(popupSafe, false);
            var toastCg = toastGo.AddComponent<CanvasGroup>();
            toastCg.blocksRaycasts = false;
            var toast = toastGo.AddComponent<ToastUI>();
            SetField(toast, "canvasGroup", toastCg);
            ui.Toast = toast;

            // QUAN TRỌNG: 2 panel này phải CÒN ACTIVE thì OnEnable mới chạy để đăng ký
            // EventBus (OfflineReportReady / TribulationStarted). Chỉ object CON bị ẩn đi.
            // (Nếu tắt cả panel, OnEnable không bao giờ chạy ⇒ không nhận được event ⇒
            //  bảng "bế quan xuất quan" và HUD độ kiếp im lặng — lỗi rất khó tìm.)
            var offlineHost = MakeFullScreenHost(popupSafe, "Panel_Offline");
            var offline = offlineHost.AddComponent<OfflineReportPanel>();
            BuildOfflinePanelContent(offlineHost, offline);

            var tribHost = MakeFullScreenHost(popupSafe, "Panel_Tribulation");
            var trib = tribHost.AddComponent<TribulationHud>();
            BuildTribulationContent(tribHost, trib);

            // Fader phải ở trên cùng.
            var faderGo = new GameObject("ScreenFader");
            faderGo.transform.SetParent(popupGo.transform, false);
            var faderImg = faderGo.AddComponent<Image>();
            faderImg.color = Color.black;
            faderImg.raycastTarget = false;
            var faderRt = faderGo.GetComponent<RectTransform>();
            Stretch(faderRt);
            var faderCg = faderGo.AddComponent<CanvasGroup>();
            faderCg.blocksRaycasts = false;
            var fader = faderGo.AddComponent<ScreenFader>();
            SetField(fader, "fadeImage", faderImg);
            SetField(fader, "canvasGroup", faderCg);
            ui.Fader = fader;

            // ----- Nối HudController -----
            SetField(hud, "healthFill", hpFill);
            SetField(hud, "healthText", hpText);
            SetField(hud, "spiritFill", spFill);
            SetField(hud, "spiritText", spText);
            SetField(hud, "cultivationFill", cvFill);
            SetField(hud, "cultivationText", cvText);
            SetField(hud, "rateText", rateText);
            SetField(hud, "realmText", realmText);
            SetField(hud, "stageIndexText", stageText);
            SetField(hud, "breakthroughButton", breakthroughBtn);
            SetField(hud, "breakthroughCanvasGroup", breakthroughCg);
            SetField(hud, "autoBattleButton", autoBtn);
            SetField(hud, "autoBattleLabel", autoLabel);
            SetField(hud, "inventoryPanel", ui.InventoryPanel);
            SetField(hud, "alchemyPanel", ui.AlchemyPanel);
            SetField(hud, "settingsPanel", ui.SettingsPanel);
            SetField(hud, "shopPanel", ui.ShopPanel);
            SetField(hud, "inventoryButton", invBtn);
            SetField(hud, "alchemyButton", alcBtn);
            SetField(hud, "settingsButton", setBtn);
            SetField(hud, "shopButton", shopBtn);

            // QuestPanelUI: nút NHIỆM VỤ do HudController KHÔNG giữ field riêng
            // (tránh phải sửa HudController) — nối trực tiếp onClick ở đây.
            if (questBtn != null && ui.QuestPanel != null)
                questBtn.onClick.AddListener(ui.QuestPanel.Open);

            return ui;
        }

        // ------------------------------------------------------------------
        //  Panel Túi đồ
        // ------------------------------------------------------------------

        private static InventoryPanelUI BuildInventoryPanel(GameObject canvasGo, InventorySystem inv)
        {
            var panel = MakePanelRoot(canvasGo.transform, "Panel_Inventory", new Vector2(760f, 1000f));
            var bg = panel.AddComponent<Image>();
            bg.color = new Color32(38, 34, 30, 245);

            var cg = panel.GetComponent<CanvasGroup>();   // MakePanelRoot đã thêm — KHÔNG add lần 2
            var ui = panel.AddComponent<InventoryPanelUI>();

            TMP_Text title = MakeText(panel.transform, "Title", "TÚI ĐỒ",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f),
                new Vector2(600f, 50f), 38, TextAlignmentOptions.Center, ColGold);

            TMP_Text stone = MakeText(panel.transform, "Txt_Stone", "Linh thạch: 0",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -96f),
                new Vector2(400f, 34f), 24, TextAlignmentOptions.Left, ColJade);

            TMP_Text capacity = MakeText(panel.transform, "Txt_Capacity", "Túi: 0/60",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -96f),
                new Vector2(300f, 34f), 22, TextAlignmentOptions.Right, ColPaper);

            // Grid 5 cột × 12 hàng cho 60 ô.
            var gridGo = new GameObject("Grid", typeof(RectTransform));
            gridGo.transform.SetParent(panel.transform, false);
            var gridRt = gridGo.GetComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(0.5f, 1f);
            gridRt.anchorMax = new Vector2(0.5f, 1f);
            gridRt.pivot = new Vector2(0.5f, 1f);
            gridRt.anchoredPosition = new Vector2(0f, -140f);
            gridRt.sizeDelta = new Vector2(660f, 720f);

            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(120f, 120f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            // Prefab slot dựng runtime rồi lưu thành prefab asset.
            GameObject slotPrefab = CreateSlotPrefab();

            Button close = MakeButton(panel.transform, "Btn_Close", "ĐÓNG",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(160f, 64f), ColMist);
            Button use = MakeButton(panel.transform, "Btn_Use", "DÙNG",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(160f, 64f), ColJade);

            SetField(ui, "slotPrefab", slotPrefab);
            SetField(ui, "content", gridGo.transform);
            SetField(ui, "canvasGroup", cg);
            SetField(ui, "closeButton", close);
            SetField(ui, "useButton", use);
            SetField(ui, "stoneText", stone);
            SetField(ui, "capacityText", capacity);

            panel.SetActive(false);
            return ui;
        }

        private static GameObject CreateSlotPrefab()
        {
            const string path = "Assets/_Project/Prefabs/Slot.prefab";
            EnsureFolder("Assets/_Project/Prefabs");

            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var slot = new GameObject("Slot", typeof(RectTransform));
            var rt = slot.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(120f, 120f);

            var bgImg = slot.AddComponent<Image>();
            bgImg.color = new Color32(26, 23, 20, 255);

            var btn = slot.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.7f, 1f);
            btn.colors = colors;

            var frame = new GameObject("Frame", typeof(RectTransform));
            frame.transform.SetParent(slot.transform, false);
            var frameImg = frame.AddComponent<Image>();
            frameImg.color = new Color32(90, 82, 70, 255);
            frameImg.raycastTarget = false;
            Stretch(frame.GetComponent<RectTransform>(), 3f);

            var icon = new GameObject("Icon", typeof(RectTransform));
            icon.transform.SetParent(slot.transform, false);
            var iconImg = icon.AddComponent<Image>();
            iconImg.raycastTarget = false;
            Stretch(icon.GetComponent<RectTransform>(), 12f);

            var countGo = new GameObject("Count", typeof(RectTransform));
            countGo.transform.SetParent(slot.transform, false);
            var tmp = countGo.AddComponent<TextMeshProUGUI>();
            tmp.raycastTarget = false;      // không chặn chạm vào nút
            tmp.text = "";
            tmp.fontSize = 26;
            tmp.color = ColPaper;
            tmp.alignment = TextAlignmentOptions.BottomRight;
            var crt = countGo.GetComponent<RectTransform>();
            Stretch(crt, 8f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(slot, path);
            UnityEngine.Object.DestroyImmediate(slot);
            return prefab;
        }

        // ------------------------------------------------------------------
        //  Panel Luyện đan
        // ------------------------------------------------------------------

        private static AlchemyPanelUI BuildAlchemyPanel(GameObject canvasGo, AlchemySystem alc)
        {
            var panel = MakePanelRoot(canvasGo.transform, "Panel_Alchemy", new Vector2(820f, 1000f));
            var bg = panel.AddComponent<Image>();
            bg.color = new Color32(38, 34, 30, 245);

            var cg = panel.GetComponent<CanvasGroup>();
            var ui = panel.AddComponent<AlchemyPanelUI>();

            MakeText(panel.transform, "Title", "LUYỆN ĐAN",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f),
                new Vector2(600f, 50f), 38, TextAlignmentOptions.Center, ColGold);

            TMP_Text status = MakeText(panel.transform, "Txt_Status", "Chọn đơn thuốc rồi khai lò.",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f),
                new Vector2(740f, 36f), 24, TextAlignmentOptions.Center, ColPaper);

            // Danh sách recipe (VerticalLayout).
            var listGo = new GameObject("RecipeList", typeof(RectTransform));
            listGo.transform.SetParent(panel.transform, false);
            var listRt = listGo.GetComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0.5f, 1f);
            listRt.anchorMax = new Vector2(0.5f, 1f);
            listRt.pivot = new Vector2(0.5f, 1f);
            listRt.anchoredPosition = new Vector2(0f, -140f);
            listRt.sizeDelta = new Vector2(740f, 340f);
            var vlg = listGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;

            GameObject recipeSlot = CreateRecipeSlotPrefab();

            // Thanh hỏa hầu + vùng vàng.
            var barBg = new GameObject("FireBar_BG", typeof(RectTransform));
            barBg.transform.SetParent(panel.transform, false);
            var barBgImg = barBg.AddComponent<Image>();
            barBgImg.color = new Color32(20, 18, 16, 255);
            var barBgRt = barBg.GetComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0.5f, 0f);
            barBgRt.anchorMax = new Vector2(0.5f, 0f);
            barBgRt.pivot = new Vector2(0.5f, 0f);
            barBgRt.anchoredPosition = new Vector2(0f, 300f);
            barBgRt.sizeDelta = new Vector2(680f, 40f);

            var zone = new GameObject("PerfectZone", typeof(RectTransform));
            zone.transform.SetParent(barBg.transform, false);
            var zoneImg = zone.AddComponent<Image>();
            zoneImg.sprite = UiSprite;
            zoneImg.color = new Color32(214, 176, 74, 90);
            zoneImg.raycastTarget = false;

            var fill = new GameObject("FireBar", typeof(RectTransform));
            fill.transform.SetParent(barBg.transform, false);
            var fillImg = fill.AddComponent<Image>();
            fillImg.sprite = UiSprite;
            fillImg.color = new Color32(214, 122, 48, 255);
            fillImg.raycastTarget = false;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            Stretch(fill.GetComponent<RectTransform>());
            fillImg.rectTransform.pivot = new Vector2(0f, 0.5f);

            TMP_Text timer = MakeText(panel.transform, "Txt_Timer", "",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 348f),
                new Vector2(300f, 34f), 24, TextAlignmentOptions.Center, ColGold);

            Button brew = MakeButton(panel.transform, "Btn_Brew", "KHAI LÒ",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-120f, 200f), new Vector2(220f, 76f), ColJade);
            Button capture = MakeButton(panel.transform, "Btn_Capture", "NGƯNG ĐAN",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(120f, 200f), new Vector2(220f, 76f), ColGold);
            capture.gameObject.SetActive(false);

            Button close = MakeButton(panel.transform, "Btn_Close", "ĐÓNG",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(150f, 60f), ColMist);

            // Popup kết quả.
            var resultGo = new GameObject("Result", typeof(RectTransform));
            resultGo.transform.SetParent(panel.transform, false);
            var resultImg = resultGo.AddComponent<Image>();
            resultImg.color = new Color32(24, 20, 18, 250);
            var resultRt = resultGo.GetComponent<RectTransform>();
            resultRt.anchorMin = new Vector2(0.5f, 0.5f);
            resultRt.anchorMax = new Vector2(0.5f, 0.5f);
            resultRt.sizeDelta = new Vector2(640f, 380f);
            var resultCg = resultGo.AddComponent<CanvasGroup>();

            TMP_Text resultText = MakeText(resultGo.transform, "Txt_Result", "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f),
                new Vector2(600f, 260f), 28, TextAlignmentOptions.Center, ColPaper);

            Button resultClose = MakeButton(resultGo.transform, "Btn_Ok", "THU NHẬN",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(240f, 64f), ColJade);

            SetField(ui, "canvasGroup", cg);
            SetField(ui, "recipeList", listGo.transform);
            SetField(ui, "recipeSlotPrefab", recipeSlot);
            SetField(ui, "brewButton", brew);
            SetField(ui, "captureButton", capture);
            SetField(ui, "closeButton", close);
            SetField(ui, "fireBar", fillImg);
            SetField(ui, "perfectZone", zoneImg);
            SetField(ui, "statusText", status);
            SetField(ui, "timerText", timer);
            SetField(ui, "resultGroup", resultCg);
            SetField(ui, "resultText", resultText);
            SetField(ui, "resultCloseButton", resultClose);

            panel.SetActive(false);
            return ui;
        }

        private static GameObject CreateRecipeSlotPrefab()
        {
            const string path = "Assets/_Project/Prefabs/RecipeSlot.prefab";
            EnsureFolder("Assets/_Project/Prefabs");

            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var slot = new GameObject("RecipeSlot", typeof(RectTransform));
            slot.GetComponent<RectTransform>().sizeDelta = new Vector2(740f, 96f);

            var bg = slot.AddComponent<Image>();
            bg.color = new Color32(30, 27, 24, 255);

            var btn = slot.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            btn.colors = colors;

            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(slot.transform, false);
            var tmp = label.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 24;
            tmp.color = ColPaper;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.raycastTarget = false;
            var lrt = label.GetComponent<RectTransform>();
            Stretch(lrt, 12f);   // phủ kín slot, chừa lề 12 px

            var prefab = PrefabUtility.SaveAsPrefabAsset(slot, path);
            UnityEngine.Object.DestroyImmediate(slot);
            return prefab;
        }

        // ------------------------------------------------------------------
        //  Panel Cài đặt
        // ------------------------------------------------------------------

        private static SettingsPanelUI BuildSettingsPanel(GameObject canvasGo)
        {
            var panel = MakePanelRoot(canvasGo.transform, "Panel_Settings", new Vector2(720f, 820f));
            var bg = panel.AddComponent<Image>();
            bg.color = new Color32(38, 34, 30, 245);
            var cg = panel.GetComponent<CanvasGroup>();
            // Tên biến `ui` trùng tên biến `ui` của BuildUI — C# cho phép (scope khác nhau),
            // nhưng tuyệt đối không được gán `ui.SettingsPanel = ...` trong BuildUI bằng biến này.
            var ui = panel.AddComponent<SettingsPanelUI>();

            MakeText(panel.transform, "Title", "CÀI ĐẶT",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f),
                new Vector2(600f, 50f), 38, TextAlignmentOptions.Center, ColGold);

            Slider master = MakeSlider(panel.transform, "Sld_Master", "Âm lượng tổng", -40f);
            Slider music = MakeSlider(panel.transform, "Sld_Music", "Nhạc nền", -160f);

            Toggle haptics = MakeToggle(panel.transform, "Tgl_Haptics", "Rung khi chạm", -290f);
            Toggle battery = MakeToggle(panel.transform, "Tgl_Battery", "Tiết kiệm pin (30 FPS)", -370f);
            Toggle offline = MakeToggle(panel.transform, "Tgl_Offline", "Tự tu luyện khi offline", -450f);

            TMP_Text version = MakeText(panel.transform, "Txt_Version", "v0.1.0",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 110f),
                new Vector2(400f, 30f), 20, TextAlignmentOptions.Center, ColDim);

            Button close = MakeButton(panel.transform, "Btn_Close", "ĐÓNG",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(260f, 68f), ColMist);

            SetField(ui, "canvasGroup", cg);
            SetField(ui, "masterVolume", master);
            SetField(ui, "musicVolume", music);
            SetField(ui, "hapticsToggle", haptics);
            SetField(ui, "batterySaverToggle", battery);
            SetField(ui, "offlineToggle", offline);
            SetField(ui, "closeButton", close);
            SetField(ui, "versionText", version);

            panel.SetActive(false);
            return ui;
        }

        // ------------------------------------------------------------------
        //  Panel Cửa hàng
        // ------------------------------------------------------------------

        private static ShopPanelUI BuildShopPanel(GameObject canvasGo, ShopSystem shop)
        {
            var panel = MakePanelRoot(canvasGo.transform, "Panel_Shop", new Vector2(820f, 1020f));
            var bg = panel.AddComponent<Image>();
            bg.color = new Color32(38, 34, 30, 245);
            var cg = panel.GetComponent<CanvasGroup>();
            var ui = panel.AddComponent<ShopPanelUI>();

            MakeText(panel.transform, "Title", "CỬA HÀNG LINH THẠCH",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f),
                new Vector2(700f, 50f), 34, TextAlignmentOptions.Center, ColGold);

            TMP_Text stones = MakeText(panel.transform, "Txt_Stone", "Linh thạch: 0",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -100f),
                new Vector2(400f, 34f), 24, TextAlignmentOptions.Left, ColJade);

            var listGo = new GameObject("List", typeof(RectTransform));
            listGo.transform.SetParent(panel.transform, false);
            var listRt = listGo.GetComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0.5f, 1f);
            listRt.anchorMax = new Vector2(0.5f, 1f);
            listRt.pivot = new Vector2(0.5f, 1f);
            listRt.anchoredPosition = new Vector2(0f, -150f);
            listRt.sizeDelta = new Vector2(740f, 700f);
            var vlg = listGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;

            GameObject slotPrefab = CreateShopSlotPrefab();

            TMP_Text feedback = MakeText(panel.transform, "Txt_Feedback", "",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 106f),
                new Vector2(700f, 34f), 22, TextAlignmentOptions.Center, ColPaper);

            Button close = MakeButton(panel.transform, "Btn_Close", "ĐÓNG",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(260f, 64f), ColMist);

            SetField(ui, "shop", shop);
            SetField(ui, "canvasGroup", cg);
            SetField(ui, "slotContainer", listGo.transform);
            SetField(ui, "slotPrefab", slotPrefab);
            SetField(ui, "closeButton", close);
            SetField(ui, "stoneText", stones);
            SetField(ui, "feedbackText", feedback);

            panel.SetActive(false);
            return ui;
        }

        private static GameObject CreateShopSlotPrefab()
        {
            const string path = "Assets/_Project/Prefabs/ShopSlot.prefab";
            EnsureFolder("Assets/_Project/Prefabs");

            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var slot = new GameObject("ShopSlot", typeof(RectTransform));
            slot.GetComponent<RectTransform>().sizeDelta = new Vector2(740f, 112f);

            var bg = slot.AddComponent<Image>();
            bg.color = new Color32(30, 27, 24, 255);
            slot.AddComponent<Button>();

            // Thứ tự TMP quan trọng: ShopPanelUI đọc theo index [0]=tên, [1]=giá, [2]=tồn.
            string[] names = { "Name", "Price", "Stock" };
            Vector2[] pos = { new Vector2(20f, -18f), new Vector2(20f, -60f), new Vector2(520f, -60f) };
            Vector2[] size = { new Vector2(480f, 36f), new Vector2(400f, 30f), new Vector2(180f, 30f) };

            for (int i = 0; i < names.Length; i++)
            {
                var go = new GameObject(names[i], typeof(RectTransform));
                go.transform.SetParent(slot.transform, false);
                var tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.fontSize = i == 0 ? 26 : 22;
                tmp.color = i == 0 ? ColPaper : ColJade;
                tmp.alignment = TextAlignmentOptions.Left;
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = pos[i];
                rt.sizeDelta = size[i];
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(slot, path);
            UnityEngine.Object.DestroyImmediate(slot);
            return prefab;
        }

        // ------------------------------------------------------------------
        //  Panel Nhiệm vụ
        // ------------------------------------------------------------------

        private static QuestPanelUI BuildQuestPanel(GameObject canvasGo, TMP_Text tracker)
        {
            // HOST giữa màn hình (luôn active) + CONTENT bên trong (bị ẩn/hiện).
            // Script nằm trên host ⇒ OnEnable luôn chạy ⇒ tracker HUD cập nhật dù panel đóng.
            var host = MakePanelRoot(canvasGo.transform, "Panel_Quest", new Vector2(860f, 1020f));
            var ui = host.AddComponent<QuestPanelUI>();

            var panel = new GameObject("Content", typeof(RectTransform));
            panel.transform.SetParent(host.transform, false);
            Stretch(panel.GetComponent<RectTransform>());

            var bg = panel.AddComponent<Image>();
            bg.color = new Color32(38, 34, 30, 245);
            var cg = panel.AddComponent<CanvasGroup>();

            TMP_Text header = MakeText(panel.transform, "Title", "NHIỆM VỤ",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f),
                new Vector2(700f, 50f), 36, TextAlignmentOptions.Center, ColGold);

            TMP_Text empty = MakeText(panel.transform, "Txt_Empty", "Chưa có nhiệm vụ nào.",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(600f, 60f), 24, TextAlignmentOptions.Center, ColDim);

            var listGo = new GameObject("List", typeof(RectTransform));
            listGo.transform.SetParent(panel.transform, false);
            var listRt = listGo.GetComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0.5f, 1f);
            listRt.anchorMax = new Vector2(0.5f, 1f);
            listRt.pivot = new Vector2(0.5f, 1f);
            listRt.anchoredPosition = new Vector2(0f, -110f);
            listRt.sizeDelta = new Vector2(780f, 780f);
            var vlg = listGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;

            GameObject entryPrefab = CreateQuestEntryPrefab();

            Button close = MakeButton(panel.transform, "Btn_Close", "ĐÓNG",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(280f, 68f), ColMist);

            SetField(ui, "panelRoot", panel);
            SetField(ui, "canvasGroup", cg);
            SetField(ui, "listContainer", listGo.transform);
            SetField(ui, "questEntryPrefab", entryPrefab);
            SetField(ui, "closeButton", close);
            SetField(ui, "headerText", header);
            SetField(ui, "emptyText", empty);
            SetField(ui, "trackerText", tracker);

            panel.SetActive(false);   // chỉ ẩn nội dung
            return ui;
        }

        private static GameObject CreateQuestEntryPrefab()
        {
            const string path = "Assets/_Project/Prefabs/QuestEntry.prefab";
            EnsureFolder("Assets/_Project/Prefabs");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) is GameObject cached) return cached;

            var slot = new GameObject("QuestEntry", typeof(RectTransform));
            slot.GetComponent<RectTransform>().sizeDelta = new Vector2(780f, 148f);

            var bg = slot.AddComponent<Image>();
            bg.color = new Color32(30, 27, 24, 255);
            slot.AddComponent<Button>();

            // Thứ tự TMP: [0]=tên, [1]=mô tả, [2]=% / SẴN SÀNG
            string[] names = { "Name", "Desc", "Status" };
            Vector2[] pos = { new Vector2(24f, -14f), new Vector2(24f, -52f), new Vector2(640f, -14f) };
            Vector2[] size = { new Vector2(560f, 34f), new Vector2(600f, 60f), new Vector2(112f, 30f) };
            float[] fs = { 26f, 20f, 20f };
            Color[] colors = { ColPaper, ColDim, ColJade };

            for (int i = 0; i < names.Length; i++)
            {
                var go = new GameObject(names[i], typeof(RectTransform));
                go.transform.SetParent(slot.transform, false);
                var tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.fontSize = fs[i];
                tmp.color = colors[i];
                tmp.raycastTarget = false;
                tmp.alignment = i == 2 ? TextAlignmentOptions.Right : TextAlignmentOptions.TopLeft;
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = pos[i];
                rt.sizeDelta = size[i];
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(slot, path);
            UnityEngine.Object.DestroyImmediate(slot);
            return prefab;
        }

        // ------------------------------------------------------------------
        //  Panel Offline / Tribulation
        // ------------------------------------------------------------------

        private static void BuildOfflinePanelContent(GameObject host, OfflineReportPanel comp)
        {
            // Object CON này là `root` của component — bị ẩn/hiện, còn `host` luôn active.
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(host.transform, false);
            Stretch(content.GetComponent<RectTransform>());
            var panel = content;

            var bg = panel.AddComponent<Image>();
            bg.color = new Color32(24, 20, 18, 252);

            TMP_Text title = MakeText(panel.transform, "Title", "BẾ QUAN XUẤT QUAN",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f),
                new Vector2(700f, 60f), 40, TextAlignmentOptions.Center, ColGold);

            TMP_Text cv = MakeText(panel.transform, "Txt_Cultivation", "+0 tu vi",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f),
                new Vector2(700f, 90f), 54, TextAlignmentOptions.Center, ColJade);

            TMP_Text time = MakeText(panel.transform, "Txt_Time", "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -50f),
                new Vector2(700f, 40f), 26, TextAlignmentOptions.Center, ColPaper);

            TMP_Text warn = MakeText(panel.transform, "Txt_Cap", "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -110f),
                new Vector2(700f, 60f), 22, TextAlignmentOptions.Center, ColBlood);

            Button claim = MakeButton(panel.transform, "Btn_Claim", "THU NHẬN",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(320f, 80f), ColGold);

            SetField(comp, "root", content);
            SetField(comp, "canvasGroup", content.AddComponent<CanvasGroup>());
            SetField(comp, "titleText", title);
            SetField(comp, "cultivationText", cv);
            SetField(comp, "timeText", time);
            SetField(comp, "capWarningText", warn);
            SetField(comp, "claimButton", claim);
            content.SetActive(false);   // ẩn nội dung, KHÔNG ẩn host
        }

        private static void BuildTribulationContent(GameObject host, TribulationHud comp)
        {
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(host.transform, false);
            Stretch(content.GetComponent<RectTransform>());
            var panel = content;

            var bg = panel.AddComponent<Image>();
            bg.color = new Color32(16, 14, 22, 220);

            TMP_Text phase = MakeText(panel.transform, "Txt_Phase", "THIÊN KIẾP",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f),
                new Vector2(900f, 70f), 46, TextAlignmentOptions.Center, ColBlood);

            TMP_Text bolt = MakeText(panel.transform, "Txt_Bolt", "Đạo 0/0",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f),
                new Vector2(600f, 44f), 30, TextAlignmentOptions.Center, ColGold);

            var barGo = new GameObject("Progress_BG", typeof(RectTransform));
            barGo.transform.SetParent(panel.transform, false);
            var barBgImg = barGo.AddComponent<Image>();
            barBgImg.color = new Color32(30, 26, 24, 255);
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 1f);
            barRt.anchorMax = new Vector2(0.5f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.anchoredPosition = new Vector2(0f, -200f);
            barRt.sizeDelta = new Vector2(700f, 26f);

            var fillGo = new GameObject("Progress", typeof(RectTransform));
            fillGo.transform.SetParent(barGo.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = UiSprite;
            fillImg.color = ColBlood;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            fillImg.raycastTarget = false;
            Stretch(fillGo.GetComponent<RectTransform>());

            Button guardian = MakeButton(panel.transform, "Btn_Guardian", "DÙNG PHÁP BẢO",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(420f, 84f), ColGold);

            SetField(comp, "root", content);
            SetField(comp, "phaseText", phase);
            SetField(comp, "boltText", bolt);
            SetField(comp, "progressFill", fillImg);
            SetField(comp, "guardianButton", guardian);
            content.SetActive(false);   // ẩn nội dung, KHÔNG ẩn host
        }

        // ==================================================================
        //  BOOTSTRAP + NỐI THAM CHIẾU
        // ==================================================================

        private static void BuildBootstrap(GameBalance gb)
        {
            var go = new GameObject("=== BOOTSTRAP ===");
            // Đặt sớm nhất để tạo hệ thống trước mọi Awake khác.
            go.AddComponent<GameBootstrap>();
        }

        private static void WirePlayer(GameObject player, UIRefs ui, SystemRefs sys)
        {
            var pc = player.GetComponent<PlayerController>();
            SetField(pc, "joystick", ui.Joystick);
            SetField(pc, "stats", player.GetComponent<CharacterStats>());
            SetField(pc, "cultivation", player.GetComponent<CultivationManager>());
            SetField(pc, "spriteRenderer", player.GetComponent<SpriteRenderer>());
            SetField(pc, "meditateButton", ui.MeditateButton);
            SetField(pc, "interactButton", ui.InteractButton);
            SetField(pc, "interactRadius", 2.2f);
            SetField(pc, "interactMask", (LayerMask)LayerMask.GetMask("Interactable"));

            var fs = player.GetComponent<FlyingSwordController>();
            SetField(fs, "owner", player.GetComponent<CharacterStats>());
            SetField(fs, "orbitCenter", player.transform);
            SetField(fs, "baseSwordCount", 1);
            // Sprite phi kiếm 16×8: không có thì kiếm bay vô hình (rất khó nhận ra lỗi).
            SetField(fs, "swordSprite", MakeSquareSprite("g_sword", new Color32(196, 214, 226, 255), 16, 6));
            SetField(fs, "enemyMask", (LayerMask)LayerMask.GetMask("Enemy"));
            SetField(fs, "swordElement", SpiritElement.Kim);

            var ab = player.GetComponent<AutoBattleController>();
            SetField(ab, "stats", player.GetComponent<CharacterStats>());
            SetField(ab, "skillOrigin", player.transform);
            SetField(ab, "enemyMask", (LayerMask)LayerMask.GetMask("Enemy"));

            // Công pháp chủ tu mặc định: lấy manual đầu tiên trong registry (nếu có).
            GameBalance gb = AssetDatabase.LoadAssetAtPath<GameBalance>(DataFolder + "/GameBalance.asset");
            if (gb != null && gb.manuals != null && gb.manuals.Length > 0)
                SetField(ab, "activeManual", gb.manuals[0]);

            // CharacterStats cần bảng cảnh giới để ResolveSubStage khi đột phá.
            GameBalance gb2 = AssetDatabase.LoadAssetAtPath<GameBalance>(DataFolder + "/GameBalance.asset");
            if (gb2 != null && gb2.realms != null)
            {
                var so = new SerializedObject(player.GetComponent<CharacterStats>());
                SerializedProperty arr = so.FindProperty("realms");
                if (arr != null)
                {
                    arr.arraySize = gb2.realms.Length;
                    for (int i = 0; i < gb2.realms.Length; i++)
                        arr.GetArrayElementAtIndex(i).objectReferenceValue = gb2.realms[i];
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Nối GameManager ↔ mọi hệ thống.
            var gm = sys.GameManager;
            SetField(gm, "playerStats", player.GetComponent<CharacterStats>());
            SetField(gm, "cultivation", player.GetComponent<CultivationManager>());
            SetField(gm, "inventory", sys.Inventory);
            SetField(gm, "saveManager", sys.SaveManager);
            SetField(gm, "playerController", pc);

            // InventorySystem cần biết stats người chơi để áp trang bị.
            SetField(sys.Inventory, "playerStats", player.GetComponent<CharacterStats>());
            // AlchemySystem trừ nguyên liệu trong túi khi luyện thành công.
            SetField(sys.Alchemy, "inventory", sys.Inventory);

            // SaveManager cần 3 hệ thống để Capture/Restore.
            SetField(sys.SaveManager, "cultivation", player.GetComponent<CultivationManager>());
            SetField(sys.SaveManager, "inventory", sys.Inventory);
            SetField(sys.SaveManager, "alchemy", sys.Alchemy);
            SetField(sys.SaveManager, "statusEffects", sys.Status);
        }

        private static void WireCamera(Camera cam, Transform player)
        {
            // GameBootstrap cũng có thể tự gắn follow; tránh add trùng (2 script cùng kéo camera
            // ⇒ giật hình). Chỉ gán target.
            var follow = cam.GetComponent<SimpleCameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<SimpleCameraFollow>();
            follow.target = player;
        }

        // ==================================================================
        //  TIỆN ÍCH UI
        // ==================================================================

        private static GameObject MakeCanvas(string name, int sortingOrder, out Canvas canvas)
        {
            var go = new GameObject(name);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);   // Portrait
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;                            // ưu tiên chiều cao

            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static Transform MakeSafeArea(Transform canvas)
        {
            var go = new GameObject("SafeArea", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt);
            go.AddComponent<SafeAreaHandler>();
            return go.transform;
        }

        /// <summary>
        /// Host phủ TOÀN màn hình cho panel dạng modal (bế quan xuất quan / độ kiếp).
        /// Khác MakePanelRoot (panel nhỏ giữa màn hình), host này giãn theo safe area.
        /// </summary>
        private static GameObject MakeFullScreenHost(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());   // neo (0,0)-(1,1), offset 0
            return go;
        }

        private static GameObject MakePanelRoot(Transform parent, string name, Vector2 size = default)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            // Neo CỨNG (0.5, 0.5) + pivot giữa ⇒ panel nằm chính giữa màn hình ở mọi độ phân giải.
            // Trước đây dùng anchor stretch + sizeDelta nên panel bị lệch/co giãn sai — bug đã sửa.
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = (size == Vector2.zero) ? new Vector2(900f, 1200f) : size;
            go.AddComponent<CanvasGroup>();
            return go;
        }

        private static Image MakeBar(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
                                    Vector2 pos, Vector2 size, Color color, out TMP_Text label)
        {
            var bg = new GameObject(name + "_BG", typeof(RectTransform));
            bg.transform.SetParent(parent, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color32(20, 18, 16, 220);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = anchorMin;
            bgRt.anchorMax = anchorMax;
            bgRt.pivot = new Vector2(0f, 1f);
            bgRt.anchoredPosition = pos;
            bgRt.sizeDelta = size;

            var fill = new GameObject(name, typeof(RectTransform));
            fill.transform.SetParent(bg.transform, false);
            var fillImg = fill.AddComponent<Image>();
            fillImg.sprite = UiSprite;      // BẮT BUỘC: Filled không chạy nếu sprite == null
            fillImg.color = color;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1f;
            fillImg.raycastTarget = false;
            Stretch(fill.GetComponent<RectTransform>(), 2f);

            label = MakeText(bg.transform, name + "_Text", "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                size, 20, TextAlignmentOptions.Center, Color.white);
            return fillImg;
        }

        private static TMP_Text MakeText(Transform parent, string name, string content,
                                         Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size,
                                         float fontSize, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = PivotFor(anchorMin, anchorMax);   // pivot = góc neo ⇒ `pos` là offset từ góc
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return tmp;
        }

        private static Button MakeButton(Transform parent, string name, string label,
                                         Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
            => MakeButton(parent, name, label, anchorMin, anchorMax, pos, size, color, (Vector2?)null);

        /// <summary>
        /// Bản đầy đủ: `pivot` = null thì suy ra từ anchor. Truyền tường minh khi cần
        /// canh cụm nút theo cạnh phải (pivot.x = 1) hoặc theo tâm (pivot.x = 0.5).
        /// </summary>
        private static Button MakeButton(Transform parent, string name, string label,
                                         Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size,
                                         Color color, Vector2? pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var img = go.AddComponent<Image>();
            img.color = color;

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            btn.colors = colors;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot ?? PivotFor(anchorMin, anchorMax);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var txt = MakeText(go.transform, "Label", label,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 24,
                TextAlignmentOptions.Center, new Color32(20, 18, 16, 255));
            Stretch(txt.rectTransform);

            // Phản hồi chạm (nhún + đổi màu) — nút tự sinh không có sprite trạng thái.
            go.AddComponent<SimpleButtonTint>();
            return btn;
        }

        private static Slider MakeSlider(Transform parent, string name, string label, float yOffset)
        {
            TMP_Text lbl = MakeText(parent, name + "_Label", label,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, yOffset),
                new Vector2(400f, 34f), 24, TextAlignmentOptions.Left, ColPaper);

            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yOffset - 44f);
            rt.sizeDelta = new Vector2(560f, 44f);

            var bg = new GameObject("Background", typeof(RectTransform));
            bg.transform.SetParent(go.transform, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color32(24, 21, 19, 255);
            Stretch(bg.GetComponent<RectTransform>());

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>());

            var fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(fillArea.transform, false);
            var fillImg = fill.AddComponent<Image>();
            fillImg.sprite = UiSprite;
            fillImg.color = ColJade;
            var frt = fill.GetComponent<RectTransform>();
            Stretch(frt);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            Stretch(handleArea.GetComponent<RectTransform>());

            var handle = new GameObject("Handle", typeof(RectTransform));
            handle.transform.SetParent(handleArea.transform, false);
            var handleImg = handle.AddComponent<Image>();
            handleImg.sprite = UiSprite;
            handleImg.color = ColGold;
            var hrt = handle.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(40f, 56f);

            var slider = go.AddComponent<Slider>();
            slider.fillRect = frt;
            slider.handleRect = hrt;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;

            return slider;
        }

        private static Toggle MakeToggle(Transform parent, string name, string label, float yOffset)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(50f, yOffset);
            rt.sizeDelta = new Vector2(600f, 60f);

            var box = new GameObject("Box", typeof(RectTransform));
            box.transform.SetParent(go.transform, false);
            var boxImg = box.AddComponent<Image>();
            boxImg.color = new Color32(30, 27, 24, 255);
            var brt = box.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0.5f);
            brt.anchorMax = new Vector2(0f, 0.5f);
            brt.pivot = new Vector2(0f, 0.5f);
            brt.sizeDelta = new Vector2(52f, 52f);
            brt.anchoredPosition = Vector2.zero;

            var check = new GameObject("Checkmark", typeof(RectTransform));
            check.transform.SetParent(box.transform, false);
            var checkImg = check.AddComponent<Image>();
            checkImg.sprite = UiSprite;
            checkImg.color = ColJade;
            Stretch(check.GetComponent<RectTransform>(), 10f);

            MakeText(go.transform, "Label", label,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(330f, 0f),
                new Vector2(460f, 40f), 24, TextAlignmentOptions.Left, ColPaper);

            var toggle = go.AddComponent<Toggle>();
            toggle.targetGraphic = boxImg;
            toggle.graphic = checkImg;
            toggle.isOn = true;
            return toggle;
        }

        private static VirtualJoystick MakeJoystick(Transform parent)
        {
            var root = new GameObject("Joystick", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0f, 0f);
            rootRt.anchorMax = new Vector2(0f, 0f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.anchoredPosition = new Vector2(240f, 300f);
            rootRt.sizeDelta = new Vector2(360f, 360f);

            var hit = root.AddComponent<Image>();
            hit.sprite = UiSprite;
            hit.color = new Color(1f, 1f, 1f, 0.02f);   // gần như trong suốt nhưng vẫn nhận chạm

            var bg = new GameObject("Background", typeof(RectTransform));
            bg.transform.SetParent(root.transform, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.sprite = UiSprite;
            bgImg.color = new Color(1f, 1f, 1f, 0.14f);
            bgImg.raycastTarget = false;
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgRt.pivot = new Vector2(0.5f, 0.5f);
            bgRt.sizeDelta = new Vector2(260f, 260f);

            var handle = new GameObject("Handle", typeof(RectTransform));
            handle.transform.SetParent(bg.transform, false);
            var handleImg = handle.AddComponent<Image>();
            handleImg.sprite = UiSprite;
            handleImg.color = new Color32(214, 176, 74, 190);
            handleImg.raycastTarget = false;
            var hRt = handle.GetComponent<RectTransform>();
            hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 0.5f);
            hRt.pivot = new Vector2(0.5f, 0.5f);
            hRt.sizeDelta = new Vector2(120f, 120f);

            var joy = root.AddComponent<VirtualJoystick>();
            SetField(joy, "background", bgRt);
            SetField(joy, "handle", hRt);
            SetField(joy, "handleRange", 90f);
            SetField(joy, "floatingMode", true);
            SetField(joy, "floatingRadius", 300f);
            return joy;
        }

        /// <summary>
        /// Pivot = chính góc neo. Nhờ vậy mọi lời gọi đều đọc như "cách góc 24 px",
        /// đúng thói quen đặt UI và không bị lệch nửa kích thước khi đổi anchor.
        /// </summary>
        /// <remarks>
        /// CHỈ dùng khi anchorMin == anchorMax (neo 1 điểm). Với neo giãn (0,0)-(1,1) mà đặt
        /// pivot (0,0) thì RectTransform sẽ phình ra gấp đôi — đó là lỗi làm mọi label căn giữa
        /// bị lệch. Trường hợp neo giãn ta luôn dùng pivot (0.5, 0.5).
        /// </remarks>
        private static Vector2 PivotFor(Vector2 anchorMin, Vector2 anchorMax)
        {
            if (!Mathf.Approximately(anchorMin.x, anchorMax.x) || !Mathf.Approximately(anchorMin.y, anchorMax.y))
                return new Vector2(0.5f, 0.5f);
            return new Vector2(anchorMin.x, anchorMin.y);
        }

        private static void Stretch(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        // ==================================================================
        //  SPRITE PLACEHOLDER (sinh PNG rồi import — BẮT BUỘC)
        // ==================================================================

        /// <summary>
        /// VÌ SAO KHÔNG dùng Texture2D tạo bằng `new Texture2D(...)`:
        /// Texture đó là object runtime, KHÔNG có AssetDatabase GUID. Khi lưu scene, Unity
        /// ghi reference "null" (hoặc giữ trong RAM đến khi thoát Editor) ⇒ mở lại project là
        /// toàn bộ Player/quái/nền biến thành ô hồng hoặc mất hình.
        ///
        /// Cách đúng: ghi PNG vào Assets/_Project/Art/Generated, đặt TextureImporter thành
        /// Point/PPU 16/No compression, rồi LoadAssetAtPath — sprite có GUID thật, lưu bền.
        /// </summary>
        private const string GenArtFolder = "Assets/_Project/Art/Generated";

        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();

        /// <summary>
        /// Sprite 8×8 TRẮNG dùng cho mọi Image dạng Filled (thanh máu/tu vi/lửa lò).
        ///
        /// LÝ DO: `Image.type = Filled` KHÔNG có tác dụng khi `Image.sprite == null` —
        /// Unity vẽ nguyên ô chữ nhật và bỏ qua `fillAmount`. Hậu quả: thanh máu đầy 100%
        /// vĩnh viễn dù người chơi mất máu (lỗi im lặng, rất dễ bị bỏ qua khi test nhanh).
        /// Gán sprite 1 màu + Type.Filled thì fillAmount mới cắt đúng.
        /// </summary>
        private static Sprite UiSprite
        {
            get
            {
                if (_spriteCache.TryGetValue("g_ui_white", out Sprite cached) && cached != null) return cached;
                var px = new Color32[64];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                Sprite sp = SaveSpriteAsset("g_ui_white", px, 8, 8);
                _spriteCache["g_ui_white"] = sp;
                return sp;
            }
        }

        private static Sprite MakeSquareSprite(string key, Color32 color, int w = 16, int h = 16)
        {
            if (_spriteCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            var px = new Color32[w * h];
            // Viền tối hơn để nhìn rõ khối (giả lập sprite pixel art có outline).
            Color32 edge = new Color32(
                (byte)Mathf.Max(0, color.r - 40),
                (byte)Mathf.Max(0, color.g - 40),
                (byte)Mathf.Max(0, color.b - 40), color.a);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = x == 0 || y == 0 || x == w - 1 || y == h - 1;
                    px[y * w + x] = border ? edge : color;
                }
            }

            Sprite sp = SaveSpriteAsset(key, px, w, h);
            _spriteCache[key] = sp;
            return sp;
        }

        /// <summary>Nhân vật 16×24: đầu + thân + chân, đủ để thấy hướng nhìn.</summary>
        private static Sprite MakeCharacterSprite() => MakeCharacterSprite(new Color32(226, 214, 180, 255), 16, 24);

        private static Sprite MakeCharacterSprite(Color32 robe, int w, int h)
        {
            string key = $"char_{robe.r}_{robe.g}_{robe.b}_{w}x{h}";
            if (_spriteCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            var px = new Color32[w * h];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 skin = new Color32(232, 202, 172, 255);
            Color32 dark = new Color32(
                (byte)Mathf.Max(0, robe.r - 50),
                (byte)Mathf.Max(0, robe.g - 50),
                (byte)Mathf.Max(0, robe.b - 50), 255);

            // Texture2D có gốc ở ĐÁY (y = 0 là chân sprite), nên `v` = khoảng cách từ chân lên.
            int cx = w / 2;
            int headBottom = h - 7;   // 7 pixel đầu
            int bodyBottom = 4;       // thân từ pixel 4 đến headBottom-1

            for (int v = 0; v < h; v++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool inHead = v >= headBottom && Mathf.Abs(x - cx) <= 2;
                    bool inBody = v >= bodyBottom && v < headBottom && Mathf.Abs(x - cx) <= 3;
                    bool inLegs = v < bodyBottom && Mathf.Abs(x - cx) == 2;

                    Color32 c;
                    if (inHead) c = skin;
                    else if (inBody) c = (Mathf.Abs(x - cx) == 3) ? dark : robe;
                    else if (inLegs) c = dark;
                    else c = clear;

                    px[v * w + x] = c;
                }
            }

            Sprite sp = SaveSpriteAsset(key, px, w, h);
            _spriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Ghi PixelData ra PNG → import với Point filter, PPU 16, không nén → trả Sprite có GUID.
        /// Nếu file đã tồn tại thì dùng lại (không ghi đè ⇒ không làm dirty VCS mỗi lần chạy).
        /// </summary>
        private static Sprite SaveSpriteAsset(string key, Color32[] pixels, int w, int h)
        {
            EnsureFolder(GenArtFolder);
            string assetPath = $"{GenArtFolder}/{key}.png";

            // Đường dẫn vật lý: Application.dataPath = <project>/Assets
            string fullPath = Application.dataPath + assetPath.Substring("Assets".Length);

            if (!File.Exists(fullPath))
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.SetPixels32(pixels);
                tex.Apply(false, false);
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);   // giải phóng texture tạm

                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

                // Cấu hình import cho pixel art (đúng Chương 2 của tài liệu).
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 16f;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.SaveAndReimport();
                }
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
                Debug.LogError($"[SceneBuilder] Không nạp được sprite {assetPath}");
            return sprite;
        }

        // ==================================================================
        //  BUILD SETTINGS
        // ==================================================================

        private static void AddToBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
                if (scenes[i].path == scenePath) return;   // đã có

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ==================================================================
        //  GÁN FIELD BẰNG SERIALIZEDOBJECT
        // ==================================================================

        /// <summary>
        /// Gán một private [SerializeField] theo TÊN. Dùng SerializedObject nên không cần
        /// reflection, giữ được prefab/scene dirty đúng cách và hỗ trợ Undo.
        ///
        /// Nếu field không tồn tại (ví dụ bạn đổi tên biến), in cảnh báo rõ ràng thay vì
        /// im lặng — đây là lỗi khó debug nhất khi dùng tool sinh scene.
        /// </summary>
        private static void SetField(UnityEngine.Object target, string fieldName, object value)
        {
            if (target == null)
            {
                Debug.LogWarning($"[SceneBuilder] SetField: target null (field '{fieldName}').");
                return;
            }

            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogWarning($"[SceneBuilder] '{target.GetType().Name}' không có field tuần tự hoá '{fieldName}'.");
                return;
            }

            switch (prop.propertyType)
            {
                case SerializedPropertyType.ObjectReference:
                    prop.objectReferenceValue = value as UnityEngine.Object;
                    break;

                case SerializedPropertyType.String:
                    prop.stringValue = value as string ?? string.Empty;
                    break;

                case SerializedPropertyType.Boolean:
                    prop.boolValue = value is bool b && b;
                    break;

                case SerializedPropertyType.Integer:
                    // long/ulong dùng chung propertyType Integer nhưng phải set longValue,
                    // set intValue sẽ tràn số khi giá trị > 2.1 tỷ.
                    if (prop.type == "long" || prop.type == "ulong" || prop.type == "long long")
                        prop.longValue = Convert.ToInt64(value);
                    else
                        prop.intValue = Convert.ToInt32(value);
                    break;

                case SerializedPropertyType.LayerMask:
                    // LayerMask là struct; gán qua intValue của layerMask.
                    prop.intValue = value is LayerMask lm ? lm.value : Convert.ToInt32(value);
                    break;

                case SerializedPropertyType.Float:
                    prop.floatValue = Convert.ToSingle(value);
                    break;

                case SerializedPropertyType.Enum:
                    // `enumValueIndex` là CHỈ SỐ trong danh sách tên enum, KHÔNG phải giá trị.
                    // Với SpiritElement { None=0, Kim=1, Mộc=2, ... } thì trùng nhau nên dễ
                    // tưởng là đúng — nhưng chỉ cần ai đó xen một giá trị (vd. None = -1 hoặc
                    // đánh số cách quãng) là gán sai âm thầm. `intValue` mới là giá trị thật.
                    prop.intValue = Convert.ToInt32(value);
                    break;

                case SerializedPropertyType.Color:
                    prop.colorValue = value is Color c ? c : Color.white;
                    break;

                case SerializedPropertyType.Vector2:
                    prop.vector2Value = value is Vector2 v2 ? v2 : Vector2.zero;
                    break;

                case SerializedPropertyType.Vector3:
                    prop.vector3Value = value is Vector3 v3 ? v3 : Vector3.zero;
                    break;

                default:
                    Debug.LogWarning($"[SceneBuilder] Field '{fieldName}' kiểu {prop.propertyType} chưa hỗ trợ gán tự động.");
                    break;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Gán field cho component kiểu cụ thể (nullable: dùng khi addComponent bằng reflection).</summary>
        private static void SetField(Component comp, string fieldName, object value) => SetField((UnityEngine.Object)comp, fieldName, value);
    }
}
#endif
