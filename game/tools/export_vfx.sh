#!/usr/bin/env bash
# Export toàn bộ VFX từ repo pixelfx vào game/assets/vfx/ (chạy ở GỐC repo pixelfx).
# Nạp lại:  bash game/tools/export_vfx.sh
# Muốn đổi màu hệ: thêm biến thể bằng --opts '{"palette":[...]}' (ramp 8 màu tối→sáng).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"     # gốc repo pixelfx
OUT="/tmp/vfxout"
DEST="$ROOT/game/assets/vfx"
cd "$ROOT"

# ---- ramp màu ngũ hành (8 màu tối→sáng, đúng format PAL của pixelfx) ----
KIM='["#140e06","#4a2c08","#86520c","#c48412","#f0b424","#ffe066","#fff6c4","#ffffff"]'   # kim (vàng kim)
MOC='["#0c1a0e","#163418","#225224","#357530","#4f9a3a","#7cc048","#b4e070","#e4ffb0"]'   # mộc
THUY='["#081830","#0e2e5a","#14508c","#1c76bc","#36a2e0","#78ccf4","#c4ecff","#ffffff"]'  # thủy
HOA='["#1f0b10","#4a1118","#8c1d1c","#cc3a1a","#f2701f","#ffae35","#ffe27a","#fff8d6"]'   # hỏa
THO='["#140e0a","#2a1e14","#47321e","#69492a","#8e6638","#b88a52","#dcb47c","#ffffff"]'   # thổ
LOI='["#0a0f2e","#172a78","#2550d0","#3f8cff","#7cc8ff","#c8f0ff","#e8f6ff","#ffffff"]'   # lôi

# ---- 12 effect cơ bản ----
node tools/render.mjs \
  arcane/rune-circle arcane/magic-circle-cast arcane/mana-burst arcane/portal \
  fire/spirit-flame lightning/lightning-strike holy/heal-aoe ui/level-up \
  pickups/gem-spin melee/sword-slash spawn/poof \
  --sheet --no-actor --fps 20 --out "$OUT"

# ambient dài: fps thấp cho sheet gọn (không vượt texture 4096 trên mobile)
node tools/render.mjs weather/fireflies weather/rain --sheet --no-actor --fps 8 --out "$OUT"

# ---- biến thể ngũ hành cho mana-burst (đổi theo linh căn nhân vật) ----
i=0
for he in kim moc thuy hoa tho loi; do
  case $he in
    kim)  PAL="$KIM";;  moc) PAL="$MOC";;  thuy) PAL="$THUY";;
    hoa)  PAL="$HOA";;  tho) PAL="$THO";;  loi) PAL="$LOI";;
  esac
  i=$((i+1))
  node tools/render.mjs arcane/mana-burst --sheet --no-actor --fps 30 \
    --opts "{\"palette\":$PAL,\"seed\":$((9+i))}" --out "$OUT-he-$he"
done

# ---- copy về game/assets/vfx (tên phẳng: <tên>.png/json) ----
mkdir -p "$DEST"
for f in "$OUT"/*/*/*.png "$OUT"/*/*/*.json; do
  cp "$f" "$DEST/$(basename "$f")"
done
for he in kim moc thuy hoa tho loi; do
  for f in "$OUT-he-$he"/arcane/mana-burst/mana-burst.{png,json}; do
    cp "$f" "$DEST/mana-burst-$he.${f##*.}"
  done
done
echo "OK -> $DEST  ($(ls "$DEST" | wc -l) files)"
