#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TuTien.EditorTools
{
    /// <summary>
    /// SINH ICON APP TỪ CODE — không cần file PNG nguồn, không cần Photoshop.
    ///
    /// VÌ SAO: Play Store BẮT BUỘC có icon 512×512, và trên máy Android icon hiển thị phải
    /// có "Adaptive Icon" (nền + tiền cảnh) từ API 26. Project chưa có art icon thật, mà
    /// thiếu icon thì APK vẫn cài được nhưng hiện icon xám mặc định của Unity — trông như app lỗi.
    ///
    /// CÁCH LÀM: vẽ pixel bằng code (không cần texture nguồn) rồi lưu ra PNG + set texture
    /// importer thành Sprite, sau đó gán vào PlayerSettings cho cả 6 kích thước Android.
    ///
    /// HÌNH VẼ: nền gradient xanh đêm → gột "LINH" 32×32 cách điệu: một thanh kiếm dọc
    /// màu bạc + luồng khí xanh, đặt trên vầng trăng. Đơn sắc, dễ nhận ở 48×48.
    ///
    /// MENU: Tu Tiên ▸ 6c. Sinh Icon App (512/192/144/96/72/48)
    ///
    /// THAY BẰNG ICON THẬT: chỉ cần ghi đè các file trong Assets/_Project/Art/Icon/ rồi chạy lại menu.
    /// </summary>
    public static class IconGenerator
    {
        private const string IconFolder = "Assets/_Project/Art/Icon";

        /// <summary>Các kích thước Android cần (legacy icon). 512 là bắt buộc cho Play Store.</summary>
        private static readonly int[] Sizes = { 512, 192, 144, 96, 72, 48 };

        // Bảng màu (RGBA 0..1) — tông "tu tiên ban đêm": xanh đêm + trăng bạc + khí lam.
        private static readonly Color NightTop = new Color(0.08f, 0.10f, 0.22f, 1f);
        private static readonly Color NightBottom = new Color(0.18f, 0.14f, 0.32f, 1f);
        private static readonly Color Moon = new Color(0.96f, 0.94f, 0.82f, 1f);
        private static readonly Color MoonGlow = new Color(0.96f, 0.94f, 0.82f, 0.18f);
        private static readonly Color SwordBlade = new Color(0.88f, 0.94f, 1.00f, 1f);
        private static readonly Color SwordEdge = new Color(0.55f, 0.72f, 0.95f, 1f);
        private static readonly Color SwordHilt = new Color(0.85f, 0.66f, 0.30f, 1f);
        private static readonly Color QiGlow = new Color(0.35f, 0.85f, 0.95f, 0.55f);

        [MenuItem("Tu Tiên/6c. Sinh Icon App (512/192/144/96/72/48)", priority = 62)]
        public static void GenerateMenu()
        {
            string[] paths = GenerateAll();
            if (paths.Length == 0)
            {
                EditorDialogs.Error("Sinh icon thất bại", "Không tạo được file PNG. Xem Console.");
                return;
            }

            EditorDialogs.Info("Đã sinh icon",
                $"Đã tạo {paths.Length} icon trong {IconFolder}\n" +
                "và gán vào Player Settings ▸ Icon (Android).\n\n" +
                "Muốn dùng icon riêng: ghi đè các PNG cùng tên rồi chạy lại menu này.");
        }

        /// <summary>Sinh + gán icon. Trả về danh sách đường dẫn đã tạo (rỗng = lỗi).</summary>
        public static string[] GenerateAll()
        {
            EnsureFolder(IconFolder);

            var made = new System.Collections.Generic.List<string>(Sizes.Length);
            foreach (int size in Sizes)
            {
                string path = $"{IconFolder}/icon_{size}.png";
                if (!WritePng(path, size)) continue;
                ConfigureImporter(path);
                made.Add(path);
            }

            if (made.Count > 0)
            {
                AssetDatabase.Refresh();
                AssignToPlayerSettings(made.ToArray());
                AssetDatabase.SaveAssets();
                Debug.Log($"[IconGenerator] Đã sinh {made.Count} icon ({string.Join(", ", Sizes)} px) + gán PlayerSettings.");
            }

            return made.ToArray();
        }

        // ==================================================================
        //  VẼ
        // ==================================================================

        private static bool WritePng(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Toạ độ chuẩn hoá, gốc giữa, y hướng lên.
                    float u = (x + 0.5f) / size;
                    float v = (y + 0.5f) / size;

                    Color c = Background(u, v);
                    c = Blend(c, MoonGlow, MoonGlowAlpha(u, v));
                    c = Blend(c, Moon, MoonAlpha(u, v));
                    c = Blend(c, QiGlow, QiAlpha(u, v));
                    c = Blend(c, SwordEdge, SwordEdgeAlpha(u, v));
                    c = Blend(c, SwordBlade, SwordBladeAlpha(u, v));
                    c = Blend(c, SwordHilt, HiltAlpha(u, v));

                    px[y * size + x] = c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);

            // PNG cho PlayerSettings phải là file thật; Tex2D.EncodeToPNG là cách duy nhất
            // không cần thư viện ngoài (không dùng System.Drawing — không có trên Linux/macOS).
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            if (png == null || png.Length == 0)
            {
                Debug.LogError($"[IconGenerator] EncodeToPNG trả rỗng cho {path}");
                return false;
            }

            try
            {
                File.WriteAllBytes(path, png);
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[IconGenerator] Không ghi được {path}: {e.Message}");
                return false;
            }
        }

        /// <summary>Nền: gradient chéo + vignette nhẹ để icon không bị "dẹt" khi bo tròn.</summary>
        private static Color Background(float u, float v)
        {
            Color c = Color.Lerp(NightBottom, NightTop, v);

            // Vignette: tối 4 góc, sáng giữa.
            float dx = u - 0.5f, dy = v - 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy) / 0.7071f;
            return Color.Lerp(c, c * 0.62f, Mathf.Clamp01(d * d));
        }

        // ----- Trăng -----
        private static Vector2 _moonCenter = new Vector2(0.34f, 0.68f);
        private const float MoonRadius = 0.175f;

        private static float MoonAlpha(float u, float v)
        {
            float d = Vector2.Distance(new Vector2(u, v), _moonCenter);
            // Rìa mềm 1.5 px chuẩn hoá để không bị răng cưa ở 48×48.
            return Mathf.Clamp01((MoonRadius - d) / 0.012f);
        }

        private static float MoonGlowAlpha(float u, float v)
        {
            float d = Vector2.Distance(new Vector2(u, v), _moonCenter);
            if (d <= MoonRadius) return 0f;
            float t = Mathf.Clamp01(1f - (d - MoonRadius) / 0.22f);
            return t * t * 0.9f;
        }

        // ----- Thanh kiếm dọc, hơi nghiêng 12° -----
        // Trục kiếm: đi qua tâm, hướng từ dưới-trái lên trên-phải.
        private static readonly Vector2 SwordDir = new Vector2(0.2079f, 0.9781f);   // sin/cos 12°
        private static readonly Vector2 SwordPerp = new Vector2(0.9781f, -0.2079f); // pháp tuyến
        private static readonly Vector2 SwordCenter = new Vector2(0.52f, 0.42f);

        private static float SwordCoord(float u, float v)
        {
            var p = new Vector2(u, v) - SwordCenter;
            return Vector2.Dot(p, SwordPerp);   // khoảng cách ngang tới trục kiếm
        }

        private static float SwordAlong(float u, float v)
        {
            var p = new Vector2(u, v) - SwordCenter;
            return Vector2.Dot(p, SwordDir);    // vị trí dọc theo kiếm: âm = chuôi, dương = mũi
        }

        private static float SwordBladeAlpha(float u, float v)
        {
            float across = Mathf.Abs(SwordCoord(u, v));
            float along = SwordAlong(u, v);

            // Lưỡi kiếm: từ along = -0.02 tới 0.30, thuôn nhọn về mũi.
            if (along < -0.02f || along > 0.30f) return 0f;

            // Bề rộng giảm dần về mũi (0.030 → 0.002).
            float t = Mathf.InverseLerp(-0.02f, 0.30f, along);
            float halfWidth = Mathf.Lerp(0.030f, 0.002f, t * t);
            return Mathf.Clamp01((halfWidth - across) / 0.006f);
        }

        private static float SwordEdgeAlpha(float u, float v)
        {
            // Viền sáng quanh lưỡi: rộng hơn lưỡi 1 chút nhưng mờ dần.
            float across = Mathf.Abs(SwordCoord(u, v));
            float along = SwordAlong(u, v);
            if (along < -0.03f || along > 0.30f) return 0f;

            float t = Mathf.InverseLerp(-0.03f, 0.30f, along);
            float halfWidth = Mathf.Lerp(0.040f, 0.008f, t * t);
            return Mathf.Clamp01((halfWidth - across) / 0.012f) * 0.55f;
        }

        private static float HiltAlpha(float u, float v)
        {
            float across = Mathf.Abs(SwordCoord(u, v));
            float along = SwordAlong(u, v);

            // Chuôi: along ∈ [-0.155, -0.045], bề rộng 0.018
            if (along < -0.155f || along > -0.045f) return 0f;

            // Chắn tay (guard) nằm ngang ở along ≈ -0.045, rộng hơn chuôi.
            bool guard = Mathf.Abs(along + 0.045f) < 0.012f && across < 0.055f;
            if (guard) return 1f;

            return Mathf.Clamp01((0.018f - across) / 0.006f);
        }

        private static float QiAlpha(float u, float v)
        {
            // Luồng khí: 3 vòng cung quanh lưỡi kiếm, tạo cảm giác "kiếm khí".
            float across = Mathf.Abs(SwordCoord(u, v));
            float along = SwordAlong(u, v);
            if (along < -0.20f || along > 0.36f) return 0f;

            // Dao động hình sin → các dải sáng cách đều.
            float wave = Mathf.Sin((along + across * 1.6f) * 34f);
            float band = Mathf.Clamp01((wave - 0.4f) / 0.6f);

            // Chỉ hiện gần lưỡi, mờ dần khi ra xa.
            float falloff = Mathf.Clamp01(1f - across / 0.16f);
            return band * falloff * 0.5f;
        }

        // ==================================================================
        //  IMPORT + GÁN PLAYER SETTINGS
        // ==================================================================

        private static void ConfigureImporter(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;   // icon scale xuống nên Bilinear đẹp hơn Point
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }

        /// <summary>
        /// Gán icon cho Android theo ĐÚNG thứ tự Unity mong đợi.
        ///
        /// Unity 2022.3: `PlayerSettings.SetIconsForTargetGroup(group, textures, kind)`.
        /// Thứ tự kind của Android (BuildTargetGroup.Android):
        ///   [0] Icon 48   [1] Icon 72   [2] Icon 96
        ///   [3] Icon 144  [4] Icon 192  [5] Icon 512 (không hiển thị trên máy, Play Store dùng)
        /// Số phần tử PHẢI bằng `PlayerSettings.GetIconSizesForTargetGroup(group).Length`,
        /// nếu thiếu/thừa Unity sẽ cảnh báo và bỏ qua (icon vẫn là mặc định).
        /// </summary>
        private static void AssignToPlayerSettings(string[] created)
        {
            var sizes = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Android);
            if (sizes == null || sizes.Length == 0)
            {
                Debug.LogWarning("[IconGenerator] Không lấy được danh sách kích thước icon Android.");
                return;
            }

            // Map size → texture đã tạo.
            var bySize = new System.Collections.Generic.Dictionary<int, Texture2D>();
            foreach (string path in created)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null) continue;
                bySize[tex.width] = tex;
            }

            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < sizes.Length; i++)
            {
                // Unity có thể yêu cầu cả size lạ (mip) — chọn texture lớn nhất không nhỏ hơn.
                if (bySize.TryGetValue(sizes[i].width, out var exact)) { icons[i] = exact; continue; }

                Texture2D best = null;
                foreach (var kv in bySize)
                    if (kv.Key >= sizes[i].width && (best == null || kv.Key < best.width))
                        best = kv.Value;

                icons[i] = best ?? bySize[512];
            }

            try
            {
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, icons);
                Debug.Log($"[IconGenerator] Đã gán {icons.Length} icon Android.");
            }
            catch (System.ArgumentException e)
            {
                // SetIconsForTargetGroup ném nếu số lượng sai — log rõ để dễ sửa.
                Debug.LogWarning($"[IconGenerator] Không gán được icon ({e.Message}). " +
                                 $"Unity cần {sizes.Length} texture, ta có {icons.Length}. " +
                                 "Gán tay: Player Settings ▸ Icon ▸ Android.");
            }
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;

            // Tạo từng cấp: Assets → Assets/_Project → …/Art → …/Art/Icon
            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Color Blend(Color dst, Color src, float alpha)
        {
            if (alpha <= 0f) return dst;
            float a = Mathf.Clamp01(src.a * alpha);
            Color rgb = Color.Lerp(dst, src, a);
            rgb.a = 1f;
            return rgb;
        }
    }
}
#endif
