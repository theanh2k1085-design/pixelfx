#!/usr/bin/env node
// Đồng bộ hiệu ứng pixel pixelfx → project Unity (Resources/Atlas).
//
//   node tutien/tools/sync-fx.mjs                       # catalog mặc định (11 hiệu ứng)
//   node tutien/tools/sync-fx.mjs --no-render           # chỉ copy sheet đã có trong records/
//   node tutien/tools/sync-fx.mjs melee/sword-slash     # render + copy thêm hiệu ứng chỉ định
//
// Tên asset: "Fx" + PascalCase(basename). Ví dụ lightning/lightning-strike → FxLightningStrike.
// FxIndex.json LUÔN được dựng lại từ TOÀN BỘ file .png đang có trong Atlas,
// nên chạy nhiều lần với danh sách khác nhau sẽ KHÔNG làm mất entry cũ.

import { existsSync, mkdirSync, copyFileSync, readFileSync, readdirSync, unlinkSync } from "node:fs";
import { join, basename } from "node:path";
import { ROOT, save } from "../../tools/lib/fxlib.mjs";
import { execFileSync } from "node:child_process";

// Catalog mặc định cho game Tu Tiên: id pixelfx → tên asset Unity.
const DEFAULTS = [
  ["lightning/lightning-strike", "FxLightningStrike"], // đạo sét giáng trong độ kiếp
  ["lightning/storm-cloud",      "FxStormCloud"],      // kiếp vân tụ hội
  ["arcane/magic-circle-cast",   "FxMagicCircleCast"], // trận pháp tĩnh tọa
  ["holy/blessing",              "FxBlessing"],        // hào quang thăng cảnh giới
  ["pickups/coin-spin",          "FxCoinSpin"],        // linh thạch rơi
  ["ui/level-up",                "FxLevelUp"],         // popup đột phá
  ["melee/sword-slash",          "FxSwordSlash"],      // kiếm khí chém
  ["fire/fire-breath",           "FxFireBreath"],      // hỏa hệ thần thông
  ["ice/ice-lance",              "FxIceLance"],        // băng hệ thần thông
  ["holy/heal",                  "FxHeal"],            // hồi huyết đan
  ["projectiles/energy-disc",    "FxEnergyDisc"],      // đạn linh lực của quái
];

const argv = process.argv.slice(2);
const noRender = argv.includes("--no-render");
const extra = argv.filter((a) => !a.startsWith("--"));

const ASSET_ROOT = join(ROOT, "tutien", "unity-project", "Assets", "_Project");
const OUT_DIR = join(ASSET_ROOT, "Resources", "Atlas");
mkdirSync(OUT_DIR, { recursive: true });

const pascal = (s) =>
  basename(s)
    .split("-")
    .map((p) => p.charAt(0).toUpperCase() + p.slice(1))
    .join("");

// Gộp catalog mặc định + id truyền vào (không trùng).
const plan = [...DEFAULTS];
for (const id of extra) {
  const name = "Fx" + pascal(id);
  if (!plan.some(([pid]) => pid === id)) plan.push([id, name]);
}

// 1. Render (trừ khi --no-render). Render cả danh sách mặc định vì có thể máy khác chưa có records/.
const toRender = noRender ? [] : plan.filter(([id]) => !existsSync(join(ROOT, "records", ...id.split("/"), `${basename(id)}.png`))).map(([id]) => id);
// Với id truyền vào tay: luôn render lại (người dùng có thể vừa sửa effect).
const forced = noRender ? [] : extra;
const renderList = [...new Set([...toRender, ...forced])];

if (renderList.length) {
  try {
    execFileSync(process.execPath, [join(ROOT, "tools", "render.mjs"), ...renderList, "--sheet"], { cwd: ROOT, stdio: "inherit" });
  } catch (e) {
    console.error("! render.mjs lỗi — tiếp tục copy những sheet đã có trong records/.");
  }
}

// 2. Copy PNG/JSON vào Atlas.
for (const [id, assetName] of plan) {
  const dir = join(ROOT, "records", ...id.split("/"));
  const srcPng = join(dir, `${basename(id)}.png`);
  const srcJson = join(dir, `${basename(id)}.json`);
  if (!existsSync(srcPng)) {
    console.error(`✗ thiếu ${srcPng}\n   → chạy: node tools/render.mjs ${id} --sheet`);
    continue;
  }
  copyFileSync(srcPng, join(OUT_DIR, `${assetName}.png`));
  if (existsSync(srcJson)) copyFileSync(srcJson, join(OUT_DIR, `${assetName}.json`));
  console.log(`✓ ${id.padEnd(30)} → Resources/Atlas/${assetName}.png`);
}

// 3. Dọn file .png/.json cũ không còn trong catalog (tránh rác + index lẫn).
const known = new Set(plan.map(([, name]) => name));
const metaById = new Map(plan);
for (const f of readdirSync(OUT_DIR)) {
  if (!f.endsWith(".png") && !f.endsWith(".json")) continue;
  const stem = f.replace(/\.(png|json)$/, "");
  if (!known.has(stem) && !f.endsWith(".json.orig")) {
    console.log(`– xoá ${f} (không còn trong catalog)`);
    unlinkSync(join(OUT_DIR, f));
  }
}

// 4. Dựng lại FxIndex.json từ mọi PNG đang có.
const index = [];
for (const f of readdirSync(OUT_DIR).sort()) {
  if (!f.endsWith(".png")) continue;
  const stem = f.slice(0, -4);
  const jsonPath = join(OUT_DIR, `${stem}.json`);
  let meta = null;
  if (existsSync(jsonPath)) {
    try { meta = JSON.parse(readFileSync(jsonPath, "utf8")).meta; } catch { meta = null; }
  }
  const pf = meta?.pixelfx ?? {};
  const idOf = [...metaById].find(([, name]) => name === stem)?.[0] ?? pf.id ?? stem;
  index.push({
    id: idOf,
    name: stem,
    image: `${stem}.png`,
    fps: pf.fps ?? 30,
    frames: pf.frames ?? null,
    frameWidth: pf.frameSize?.[0] ?? null,
    frameHeight: pf.frameSize?.[1] ?? null,
    pivotX: pf.pivot?.[0] ?? 0,
    pivotY: pf.pivot?.[1] ?? 0,
    loop: !!pf.loop,
    columns: pf.columns ?? null,
  });
}

save(join(ASSET_ROOT, "Resources", "FxIndex.json"), Buffer.from(JSON.stringify(index, null, 2)));
console.log(`\n${index.length} hiệu ứng trong FxIndex.json (${OUT_DIR})`);
