#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TuTien.EditorTools
{
    /// <summary>
    /// IMPORT BẢNG 42 BẬC TỪ CSV → 10 RealmSO + CultivationBalance, VÀ sinh luôn
    /// GameBalance.asset trỏ tới tất cả asset vừa tạo.
    ///
    /// CSV chuẩn: `docs/du-lieu/bang-canh-gioi.csv` (42 dòng + header).
    /// Cột bắt buộc: globalStage,realmIndex,realmName,stageInRealm,stageName,isMajorGate,
    /// requiredCultivation,maxHealth,maxSpiritPower,attack,defense,divineSense,moveSpeed,
    /// critChance,critDamage,tribulationType,baseSuccessRate,requiresMentalDemon,uiColorHex
    ///
    /// MENU: Tu Tiên ▸ 1. Import Realm Table (CSV)
    /// </summary>
    public static class RealmTableImporter
    {
        private const string SoFolder = "Assets/_Project/Resources/Data";
        /// <summary>Đường dẫn CSV chuẩn — public để builder/CI dùng lại được.</summary>
        public const string DefaultCsvPath = "Assets/_Project/Resources/Data/bang-canh-gioi.csv";

        private const string DefaultCsv = DefaultCsvPath;

        [MenuItem("Tu Tiên/1. Import Realm Table (CSV)", priority = 10)]
        public static void ImportDefault() => Import(DefaultCsv);

        [MenuItem("Tu Tiên/1b. Import Realm Table từ file…", priority = 11)]
        public static void ImportFromDialog()
        {
            string path = EditorUtility.OpenFilePanel("Chọn CSV bảng cảnh giới", "Assets/_Project/Resources/Data", "csv");
            if (!string.IsNullOrEmpty(path)) Import(path);
        }

        public static void Import(string csvPath)
        {
            if (!File.Exists(csvPath))
            {
                Debug.LogError($"[RealmImporter] Không thấy CSV: {csvPath}");
                return;
            }

            string[] lines = File.ReadAllLines(csvPath);
            if (lines.Length < 43)
                Debug.LogWarning($"[RealmImporter] CSV chỉ có {lines.Length - 1} dòng dữ liệu (cần 42). Vẫn import phần có.");

            string[] header = lines[0].Split(',');
            var col = new Dictionary<string, int>();
            for (int i = 0; i < header.Length; i++) col[header[i].Trim()] = i;

            // Gom dòng theo realm.
            var byRealm = new Dictionary<int, List<string[]>>();
            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string[] cells = lines[i].Split(',');
                int realmIdx = int.Parse(cells[col["realmIndex"]]);
                if (!byRealm.TryGetValue(realmIdx, out var list)) { list = new List<string[]>(); byRealm[realmIdx] = list; }
                list.Add(cells);
            }

            Directory.CreateDirectory(SoFolder);
            var created = new List<RealmSO>();

            // Dictionary không đảm bảo thứ tự ⇒ sort để asset/hierarchy luôn giống nhau giữa các lần import.
            var realmKeys = new List<int>(byRealm.Keys);
            realmKeys.Sort();
            foreach (int realmIdx in realmKeys)
            {
                List<string[]> rows = byRealm[realmIdx];
                string realmName = rows[0][col["realmName"]];
                string assetPath = $"{SoFolder}/Realm_{realmIdx}_{Sanitize(realmName)}.asset";

                var realm = AssetDatabase.LoadAssetAtPath<RealmSO>(assetPath);
                bool isNew = realm == null;
                if (isNew) realm = ScriptableObject.CreateInstance<RealmSO>();

                realm.realmIndex = realmIdx;
                realm.displayName = realmName;
                ColorUtility.TryParseHtmlString(rows[0][col["uiColorHex"]], out Color uiColor);
                realm.uiColor = uiColor == default ? Color.white : uiColor;
                realm.subStages = new List<RealmSO.SubStage>(rows.Count);
                realm.description = $"{realmName}: {rows.Count} bậc.";

                foreach (string[] r in rows)
                {
                    var sub = new RealmSO.SubStage
                    {
                        name = r[col["stageName"]],
                        requiredCultivation = ParseFloat(r, col, "requiredCultivation"),
                        maxHealth = ParseFloat(r, col, "maxHealth"),
                        maxSpirit = ParseFloat(r, col, "maxSpiritPower"),
                        attack = ParseFloat(r, col, "attack"),
                        defense = ParseFloat(r, col, "defense"),
                        divineSense = ParseFloat(r, col, "divineSense"),
                        moveSpeed = ParseFloat(r, col, "moveSpeed"),
                        critChance = ParseFloat(r, col, "critChance"),
                        critDamage = ParseFloat(r, col, "critDamage"),
                        isMajorGate = ParseBool(r, col, "isMajorGate"),
                        baseSuccessRate = ParseFloat(r, col, "baseSuccessRate"),
                        requiresMentalDemon = ParseBool(r, col, "requiresMentalDemon"),
                    };

                    string trib = r[col["tribulationType"]];
                    if (trib == "TamCuu") sub.tribulation = TribulationType.TamCuu;
                    else if (trib == "LucCuu") sub.tribulation = TribulationType.LucCuu;
                    else if (trib == "CuuCuu") sub.tribulation = TribulationType.CuuCuu;
                    else sub.tribulation = TribulationType.KhongCo;

                    realm.subStages.Add(sub);
                }

                // Số phi kiếm theo đại cảnh giới (Luyện Khí 1 → Nguyên Anh 9).
                switch (realmIdx)
                {
                    case 0: realm.flyingSwordCount = 0; break;
                    case 1: realm.flyingSwordCount = 1; break;
                    case 2: realm.flyingSwordCount = 3; break;
                    case 3: realm.flyingSwordCount = 6; break;
                    default: realm.flyingSwordCount = 9; break;
                }
                realm.lifespanYears = realmIdx switch
                {
                    0 => 80, 1 => 150, 2 => 250, 3 => 400, 4 => 800,
                    5 => 1500, 6 => 3000, 7 => 5000, 8 => 8000, _ => 12000,
                };

                if (isNew) AssetDatabase.CreateAsset(realm, assetPath);
                else EditorUtility.SetDirty(realm);
                created.Add(realm);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Sinh / cập nhật GameBalance.asset.
            string gbPath = $"{SoFolder}/GameBalance.asset";
            var gb = AssetDatabase.LoadAssetAtPath<GameBalance>(gbPath);
            if (gb == null) { gb = ScriptableObject.CreateInstance<GameBalance>(); AssetDatabase.CreateAsset(gb, gbPath); }
            created.Sort((a, b) => a.realmIndex.CompareTo(b.realmIndex));
            gb.realms = created.ToArray();
            if (gb.cultivation == null)
            {
                string balPath = $"{SoFolder}/CultivationBalance.asset";
                var bal = AssetDatabase.LoadAssetAtPath<CultivationBalance>(balPath);
                if (bal == null)
                {
                    bal = ScriptableObject.CreateInstance<CultivationBalance>();
                    AssetDatabase.CreateAsset(bal, balPath);
                }
                gb.cultivation = bal;
            }
            EditorUtility.SetDirty(gb);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[RealmImporter] Đã import {created.Count} RealmSO + GameBalance từ {csvPath}");
        }

        private static float ParseFloat(string[] r, Dictionary<string, int> col, string key)
            => col.TryGetValue(key, out int idx) && idx < r.Length
                ? float.Parse(r[idx], System.Globalization.CultureInfo.InvariantCulture)
                : 0f;

        private static bool ParseBool(string[] r, Dictionary<string, int> col, string key)
        {
            if (!col.TryGetValue(key, out int idx) || idx >= r.Length) return false;
            string v = r[idx].Trim().ToLowerInvariant();
            return v == "true" || v == "1" || v == "yes";
        }

        private static string Sanitize(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Replace(' ', '_');
        }
    }
}
#endif
