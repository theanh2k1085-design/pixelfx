#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TuTien.EditorTools
{
    /// <summary>
    /// TỰ ĐỘNG CẤU HÌNH IMPORT CHO TOÀN BỘ ASSET — chạy 1 lần sau khi mở project.
    ///
    /// VÌ SAO BẮT BUỘC:
    ///   Unity import PNG với mặc định "Texture type = Default", "Read/Write = OFF",
    ///   "Compression = Normal", "Filter = Bilinear". Với game pixel art thì SAI ở cả 4 điểm:
    ///
    ///   1. Read/Write = OFF  → `Sprite.Create(tex, rect, …)` KHÔNG cắt được atlas.
    ///      UnityFxLoader ném lỗi "Texture … is not readable" và KHÔNG có hiệu ứng nào
    ///      (sét, kiếm khí, đan dược, coin) — game chạy nhưng "không có gì đẹp".
    ///   2. Filter = Bilinear → pixel art nhòe.
    ///   3. Compression = Normal (DXT/ASTC) → dấu pixel bị nhoè, đặc biệt ở sprite 16×16.
    ///   4. PPU = 100 (mặc định) → nhân vật 16 px chỉ cao 0.16 unit thay vì 1 unit.
    ///
    /// Script này chạy TỰ ĐỘNG khi:
    ///   • Mở project lần đầu (InitializeOnLoad + kiểm tra version marker)
    ///   • Chạy tay: Tu Tiên ▸ 9. Cấu hình lại import cho toàn bộ asset
    ///   • Trước mỗi build: BuildAndroid gọi EnsureAll() — chống quên
    ///
    /// CÁCH HOẠT ĐỘNG: dùng `AssetPostprocessor` KHÔNG đủ cho asset đã import rồi
    /// (postprocessor chỉ chạy khi import lại). Vì vậy ta quét `AssetDatabase.FindAssets`
    /// và set trực tiếp TextureImporter — idempotent, chạy bao nhiêu lần cũng được.
    /// </summary>
    [InitializeOnLoad]
    public static class AssetImportSetup
    {
        private const string MarkerKey = "TuTien.ImportSetup.v1";
        private const string ProjectRoot = "Assets/_Project";

        static AssetImportSetup()
        {
            // Chạy 1 lần cho mỗi project (EditorPrefs lưu theo project, không theo máy).
            EditorApplication.delayCall += () =>
            {
                if (EditorPrefs.GetBool(MarkerKey, false)) return;
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;

                EnsureAll(markDone: true);
            };
        }

        [MenuItem("Tu Tiên/9. Cấu hình lại import cho toàn bộ asset", priority = 90)]
        public static void EnsureAllMenu()
        {
            EnsureAll(markDone: true);
            EditorDialogs.Info("Đã cấu hình import",
                "Toàn bộ texture trong Assets/_Project đã được đặt:\n" +
                "• Read/Write = ON (để cắt atlas bằng code)\n" +
                "• Filter = Point (pixel art sắc nét)\n" +
                "• Compression = None (không nhoè màu)\n" +
                "• PPU = 16 (Chương 2)\n\n" +
                "Nếu Unity đang reimport, đợi vài giây rồi bấm Play.");
        }

        /// <summary>
        /// Cấu hình import cho mọi texture cần thiết. Gọi được từ bất kỳ đâu (kể cả build).
        /// </summary>
        public static void EnsureAll(bool markDone)
        {
            ConfigureAtlases();
            ConfigureGeneratedArt();
            ConfigureUiDefaults();

            AssetDatabase.SaveAssets();
            if (markDone) EditorPrefs.SetBool(MarkerKey, true);
        }

        // ------------------------------------------------------------------
        //  1. ATLAS HIỆU ỨNG (Resources/Atlas) — quan trọng nhất
        // ------------------------------------------------------------------

        private static void ConfigureAtlases()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ProjectRoot + "/Resources/Atlas" });
            if (guids.Length == 0) return;

            int changed = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                // ĐÃ đúng thì bỏ qua để không kích hoạt reimport hàng loạt (mất 30–60 s).
                if (IsAtlasConfigured(importer)) continue;

                importer.textureType = TextureImporterType.Default;   // UnityFxLoader đọc Texture2D
                importer.isReadable = true;                            // BẮT BUỘC để Sprite.Create
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.spritePixelsPerUnit = 16f;
                importer.maxTextureSize = 2048;

                importer.SaveAndReimport();
                changed++;
            }

            if (changed > 0)
                Debug.Log($"[AssetImportSetup] Đã cấu hình {changed} atlas hiệu ứng (readable · Point · None · 16 PPU).");
        }

        private static bool IsAtlasConfigured(TextureImporter imp)
        {
            return imp.textureType == TextureImporterType.Default
                && imp.isReadable
                && imp.filterMode == FilterMode.Point
                && imp.textureCompression == TextureImporterCompression.Uncompressed
                && !imp.mipmapEnabled;
        }

        // ------------------------------------------------------------------
        //  2. SPRITE PLACEHOLDER DO BUILDER SINH (Art/Generated)
        // ------------------------------------------------------------------

        private static void ConfigureGeneratedArt()
        {
            string folder = ProjectRoot + "/Art/Generated";
            if (!AssetDatabase.IsValidFolder(folder)) return;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                if (importer.textureType == TextureImporterType.Sprite
                    && importer.filterMode == FilterMode.Point
                    && Mathf.Approximately(importer.spritePixelsPerUnit, 16f)
                    && importer.textureCompression == TextureImporterCompression.Uncompressed)
                    continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------
        //  3. TRANSPARENT + KHÔNG NÉN cho texture UI (nếu sau này bạn thêm art)
        // ------------------------------------------------------------------

        private static void ConfigureUiDefaults()
        {
            string folder = ProjectRoot + "/Art/UI";
            if (!AssetDatabase.IsValidFolder(folder)) return;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                // UI dùng Sliced nên phải là Sprite và KHÔNG nén mạnh (viền 9-slice bị nhoè).
                if (importer.textureType == TextureImporterType.Sprite
                    && importer.filterMode == FilterMode.Point) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------
        //  4. KIỂM TRA: atlas có readable chưa? (BuildAndroid gọi trước khi build)
        // ------------------------------------------------------------------

        /// <summary>
        /// Trả về danh sách texture CHƯA readable. Rỗng = an toàn để build.
        /// Nếu khác rỗng, hiệu ứng sẽ im lặng không chạy — đó là lỗi khó phát hiện
        /// nhất trên máy thật (Editor chạy được, APK thì không, do import khác nhau).
        /// </summary>
        public static string[] FindUnreadableAtlases()
        {
            var result = new System.Collections.Generic.List<string>(4);
            string folder = ProjectRoot + "/Resources/Atlas";
            if (!AssetDatabase.IsValidFolder(folder)) return result.ToArray();

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && !importer.isReadable) result.Add(Path.GetFileName(path));
            }
            return result.ToArray();
        }
    }
}
#endif
