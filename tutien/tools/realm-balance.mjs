#!/usr/bin/env node
// Sinh lại toàn bộ bảng cân bằng từ công thức — chạy: node tutien/tools/realm-balance.mjs
// Xuất: docs/tu-tien/du-lieu/bang-canh-gioi.csv, realm_table.csv, realm_table.md, pacing.md
// và copy CSV vào project Unity (Resources/Data/bang-canh-gioi.csv).
// Sửa SỐ ở đầu file rồi chạy lại là toàn bộ tài liệu + game thay đổi đồng bộ.

import { writeFileSync, mkdirSync, copyFileSync } from "node:fs";
import { join } from "node:path";

const ROOT = join(import.meta.dirname, "..", "..");
const OUT = join(ROOT, "docs", "tu-tien", "du-lieu");
mkdirSync(OUT, { recursive: true });

// ---------------------------------------------------------------------------
// THAM SỐ CÂN BẰNG — chỉ sửa ở đây.
// ---------------------------------------------------------------------------
const BASE_EXP = 120;          // tu vi bậc 1
const EXP_GROWTH = 1.26;       // mỗi bậc x1.26
const GAIN_GROWTH = 1.14;      // tốc độ tu luyện nền x1.14 mỗi bậc
const MINOR_STAT = 1.18;       // mỗi bậc nhỏ x1.18 chỉ số
const MAJOR_STAT = 1.55;       // qua đại cảnh giới x1.55
const STONE_GROWTH = 1.22;     // linh thạch thưởng x1.22
const REALM_NAMES = ["Phàm Nhân", "Luyện Khí", "Trúc Cơ", "Kim Đan", "Nguyên Anh", "Hóa Thần", "Luyện Hư", "Hợp Thể", "Đại Thừa", "Độ Kiếp"];
const REALM_COLORS = ["#B0A99F", "#7ED957", "#4CC9F0", "#FFD166", "#B388FF", "#FF8FA3", "#A0E7E5", "#F4A261", "#E76F51", "#FF3B3B"];
const TRIBULATION = { 11: ["TamCuu", 0.90], 15: ["LucCuu", 0.80], 19: ["LucCuu", 0.70], 23: ["CuuCuu", 0.62], 27: ["CuuCuu", 0.55], 31: ["CuuCuu", 0.48], 35: ["CuuCuu", 0.42], 39: ["CuuCuu", 0.36] };

// ---------------------------------------------------------------------------
// Dựng 42 bậc
// ---------------------------------------------------------------------------
const stages = [{ globalStage: 1, realmIndex: 0, realmName: "Phàm Nhân", stageInRealm: 0, stageName: "Phàm Nhân" }];
for (let i = 1; i <= 9; i++) stages.push({ globalStage: 1 + i, realmIndex: 1, realmName: "Luyện Khí", stageInRealm: i, stageName: `Tầng ${i}` });
for (let ri = 2; ri <= 9; ri++)
  ["Sơ kỳ", "Trung kỳ", "Hậu kỳ", "Đỉnh phong"].forEach((sub, si) =>
    stages.push({ globalStage: stages.length + 1, realmIndex: ri, realmName: REALM_NAMES[ri], stageInRealm: si, stageName: sub }));

let hp = 180, mp = 60, atk = 18, def = 6, ds = 8, prevRealm = null;
for (const s of stages) {
  if (prevRealm !== null) {
    const k = s.realmIndex !== prevRealm ? MAJOR_STAT : MINOR_STAT;
    hp *= k; mp *= k; atk *= k; def *= k; ds *= k;
  }
  prevRealm = s.realmIndex;

  s.requiredCultivation = Math.round(BASE_EXP * Math.pow(EXP_GROWTH, s.globalStage - 1));
  s.maxHealth = Math.round(hp);
  s.maxSpiritPower = Math.round(mp);
  s.attack = Math.round(atk);
  s.defense = Math.round(def);
  s.divineSense = Math.round(ds);
  s.moveSpeed = +(3.2 + 0.02 * (s.globalStage - 1)).toFixed(2);
  s.critChance = +(0.05 + 0.002 * s.globalStage).toFixed(3);
  s.critDamage = +(1.5 + 0.005 * s.globalStage).toFixed(3);
  s.uiColorHex = REALM_COLORS[s.realmIndex];
  s.baseGain = +(1.0 * Math.pow(GAIN_GROWTH, s.globalStage - 1)).toFixed(4);
  s.baselineMinutes = +(s.requiredCultivation / s.baseGain / 60).toFixed(2);

  const trib = TRIBULATION[s.globalStage];
  s.isMajorGate = !!trib;
  s.tribulationType = trib ? trib[0] : "None";
  s.baseSuccessRate = trib ? trib[1] : 1.0;
  s.requiresMentalDemon = !!trib && s.globalStage >= 19;
  s.flyingSwordCount = s.realmIndex === 0 ? 0 : s.realmIndex === 1 ? 1 : s.realmIndex === 2 ? 3 : s.realmIndex === 3 ? 6 : 9;
  s.spiritStoneReward = Math.round(10 * Math.pow(STONE_GROWTH, s.globalStage - 1));
}

// ---------------------------------------------------------------------------
// Ghi CSV (bản đầy đủ cho Unity + bản rút gọn cho tài liệu)
// ---------------------------------------------------------------------------
const cols = ["globalStage", "realmIndex", "realmName", "stageInRealm", "stageName", "isMajorGate", "requiredCultivation",
  "maxHealth", "maxSpiritPower", "attack", "defense", "divineSense", "moveSpeed", "critChance", "critDamage",
  "tribulationType", "baseSuccessRate", "requiresMentalDemon", "uiColorHex"];
const csv = [cols.join(","), ...stages.map((s) => cols.map((k) => (typeof s[k] === "boolean" ? (s[k] ? "True" : "False") : s[k])).join(","))].join("\n");
writeFileSync(join(OUT, "bang-canh-gioi.csv"), csv + "\n");
writeFileSync(join(ROOT, "tutien", "unity-project", "Assets", "_Project", "Resources", "Data", "bang-canh-gioi.csv"), csv + "\n");

// Bảng Markdown đầy đủ 42 dòng
const md = ["| # | Cảnh giới | Bậc | Tu vi cần | Khí huyết | Linh lực | Công | Phòng | Thần thức | Tốc độ | Tỉ lệ | Kiếp |",
  "|---:|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---|"];
for (const s of stages) {
  const num = (n) => n.toLocaleString("vi-VN");
  const trib = s.tribulationType === "None" ? "—" : `${s.tribulationType} (${Math.round(s.baseSuccessRate * 100)}%)`;
  md.push(`| ${s.globalStage} | ${s.realmName} | ${s.stageName} | ${num(s.requiredCultivation)} | ${num(s.maxHealth)} | ${num(s.maxSpiritPower)} | ${num(s.attack)} | ${num(s.defense)} | ${num(s.divineSense)} | ${s.moveSpeed} | ${s.critChance} | ${trib} |`);
}
writeFileSync(join(OUT, "bang-canh-gioi.md"), md.join("\n") + "\n");

// Tốc độ (pacing): tổng thời gian mỗi đại cảnh giới
const totalBase = stages.reduce((a, s) => a + s.baselineMinutes, 0);
const rows = ["| Cảnh giới | Số bậc | Tu vi cộng dồn | Thời gian nền | Chơi chăm (×3) | Idle/ngày (×1.0) |", "|---|---:|---:|---:|---:|---:|"];
for (let ri = 0; ri < 10; ri++) {
  const rs = stages.filter((s) => s.realmIndex === ri);
  const min = rs.reduce((a, s) => a + s.baselineMinutes, 0);
  const exp = rs.reduce((a, s) => a + s.requiredCultivation, 0);
  rows.push(`| ${REALM_NAMES[ri]} | ${rs.length} | ${exp.toLocaleString("vi-VN")} | ${(min / 60).toFixed(2)} giờ | ${(min / 60 / 3).toFixed(2)} giờ | ${(min / 1440).toFixed(2)} ngày (×24/7) |`);
}
rows.push("", `**Tổng thời gian nền để đạt Độ Kiếp Đỉnh phong:** ${(totalBase / 60).toFixed(1)} giờ chơi tích cực ` +
  `(≈ ${(totalBase / 60 / 3).toFixed(1)} giờ nếu dùng hệ số linh căn ×2.5–3.0 và công pháp ×1.5, ` +
  `hoặc ≈ ${Math.ceil(totalBase / 60 / 12)} ngày nếu treo máy 12 h/ngày, ` +
  `hoặc ≈ ${Math.ceil(totalBase / 60 / 24)} ngày nếu treo máy 24/24).`);
writeFileSync(join(OUT, "nhip-do-tien-trinh.md"), rows.join("\n") + "\n");

console.log(`42 bậc · tổng ${(totalBase / 60).toFixed(1)} giờ nền · CSV + Markdown đã sinh.`);
