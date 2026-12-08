#!/usr/bin/env bash
# ==============================================================================
#  BUILD APK / AAB CHO GAME TU TIÊN — chạy trên máy KHÔNG cần mở Unity Editor
# ==============================================================================
#
#  Script này gọi Unity ở chế độ batchmode (headless): Unity vẫn phải được CÀI trên
#  máy (hoặc trong container CI), nhưng KHÔNG cần mở giao diện, KHÔNG cần bấm menu.
#
#  Dùng:
#     ./build-apk.sh                     # APK release (test cài tay)
#     ./build-apk.sh --dev               # APK development (có DebugConsole)
#     ./build-apk.sh --aab               # AAB cho Play Store
#     ./build-apk.sh --arm64-only        # AAB chỉ ARM64 (nhỏ hơn ~30%)
#     ./build-apk.sh --pipeline          # (mặc định) tự Import + Seed + Sinh scene + Build
#     ./build-apk.sh --check             # Chỉ kiểm tra cấu hình, không build
#
#  Biến môi trường:
#     UNITY_BIN   đường dẫn tới Unity (tự dò nếu bỏ trống)
#     ANDROID_SDK_ROOT / ANDROID_HOME   SDK Android (tự dò nếu bỏ trống)
#
#  Trên máy KHÔNG có Unity: dùng GitHub Actions
#     .github/workflows/build-apk.yml  (dùng Unity Personal miễn phí qua GameCI)
# ==============================================================================

set -euo pipefail

# ---------------- Đường dẫn ----------------
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_PATH="$SCRIPT_DIR/unity-project"
LOG_FILE="$SCRIPT_DIR/build.log"

# ---------------- Tham số ----------------
MODE="apk"
DEV=0
ARM64_ONLY=0
PIPELINE=0
CHECK_ONLY=0

for arg in "$@"; do
  case "$arg" in
    --dev)        DEV=1 ;;
    --aab)        MODE="aab" ;;
    --arm64-only) ARM64_ONLY=1 ;;
    --pipeline)   PIPELINE=1 ;;
    --check)      CHECK_ONLY=1 ;;
    -h|--help)
      sed -n '2,30p' "${BASH_SOURCE[0]}" | sed 's/^#  \{0,1\}//'
      exit 0 ;;
    *)
      echo "❌ Tham số không hợp lệ: $arg (dùng --help)"
      exit 2 ;;
  esac
done

# ---------------- Màu ----------------
if [ -t 1 ]; then
  C_OK=$'\033[32m'; C_ERR=$'\033[31m'; C_WARN=$'\033[33m'; C_DIM=$'\033[2m'; C_END=$'\033[0m'
else
  C_OK=''; C_ERR=''; C_WARN=''; C_DIM=''; C_END=''
fi

info()  { echo "${C_DIM}▸${C_END} $*"; }
ok()    { echo "${C_OK}✔${C_END} $*"; }
warn()  { echo "${C_WARN}!${C_END} $*"; }
fail()  { echo "${C_ERR}✘${C_END} $*" >&2; }

# ---------------- 1. Dò Unity ----------------
find_unity() {
  if [ -n "${UNITY_BIN:-}" ] && [ -x "${UNITY_BIN}" ]; then
    echo "$UNITY_BIN"; return 0
  fi

  local candidates=()

  case "$(uname -s)" in
    Darwin)
      candidates+=(
        "/Applications/Unity/Hub/Editor/2022.3.62f1/Unity.app/Contents/MacOS/Unity"
        "/Applications/Unity/Hub/Editor/2022.3.62f1/Unity.app/Contents/MacOS/Unity"
      )
      # Mọi bản 2022.3.x trong Hub
      if [ -d "/Applications/Unity/Hub/Editor" ]; then
        while IFS= read -r p; do candidates+=("$p"); done < <(
          find "/Applications/Unity/Hub/Editor" -maxdepth 1 -type d -name '2022.3*' 2>/dev/null \
            | sort -r | sed 's|$|/Unity.app/Contents/MacOS/Unity|')
      fi
      ;;
    Linux)
      if [ -d "$HOME/Unity/Hub/Editor" ]; then
        while IFS= read -r p; do candidates+=("$p"); done < <(
          find "$HOME/Unity/Hub/Editor" -maxdepth 2 -type f -name 'Unity' -path '*Editor*' 2>/dev/null | sort -r)
      fi
      candidates+=( "/opt/unity/Editor/Unity" "/usr/bin/unity-editor" )
      ;;
    *)
      # Windows (Git Bash / MSYS)
      if [ -d "/c/Program Files/Unity/Hub/Editor" ]; then
        while IFS= read -r p; do candidates+=("$p"); done < <(
          find "/c/Program Files/Unity/Hub/Editor" -maxdepth 2 -type d -name '2022.3*' 2>/dev/null \
            | sort -r | sed 's|$|/Editor/Unity.exe|')
      fi
      ;;
  esac

  for c in "${candidates[@]}"; do
    [ -x "$c" ] && { echo "$c"; return 0; }
  done
  return 1
}

echo
echo "════════════════════════════════════════════════════════════"
echo "  TU TIÊN PIXEL — BUILD ${MODE^^}$([ "$DEV" -eq 1 ] && echo ' (Development)')"
echo "════════════════════════════════════════════════════════════"

if ! UNITY="$(find_unity)"; then
  fail "Không tìm thấy Unity trên máy này."
  echo
  echo "  Bạn có 3 lựa chọn:"
  echo "    1. Cài Unity Hub + Unity 2022.3 LTS (kèm Android Build Support):"
  echo "       https://unity.com/download"
  echo "       Rồi đặt biến môi trường:  export UNITY_BIN=\"<đường dẫn Unity>\""
  echo "    2. Build trên cloud KHÔNG CẦN CÀI GÌ — dùng GitHub Actions có sẵn:"
  echo "       ${C_OK}.github/workflows/build-apk.yml${C_END}"
  echo "       → push code lên GitHub, tải APK ở tab Actions/Artifacts"
  echo "    3. Nhờ người có Unity: họ chỉ cần chạy script này."
  echo
  exit 1
fi
ok "Unity: $UNITY"

if [ ! -d "$PROJECT_PATH/Assets/_Project" ]; then
  fail "Không thấy project tại $PROJECT_PATH"
  exit 1
fi

# ---------------- 2. Kiểm tra Android module ----------------
ANDROID_PLAYER="$(dirname "$UNITY")/Data/PlaybackEngines/AndroidPlayer"
if [ ! -d "$ANDROID_PLAYER" ]; then
  warn "Không thấy Android Build Support trong bản Unity này."
  warn "Cài: Unity Hub ▸ Installs ▸ ⋮ ▸ Add modules ▸ Android Build Support (+ SDK/NDK/OpenJDK)"
  warn "Vẫn thử build — có thể module nằm ở đường dẫn khác."
fi

if [ -z "${ANDROID_SDK_ROOT:-}" ] && [ -z "${ANDROID_HOME:-}" ]; then
  if [ -d "$ANDROID_PLAYER/SDK" ]; then
    export ANDROID_SDK_ROOT="$ANDROID_PLAYER/SDK"
    info "Dùng Android SDK đi kèm Unity: $ANDROID_SDK_ROOT"
  fi
fi

# ---------------- 3. Chọn method ----------------
if [ "$CHECK_ONLY" -eq 1 ]; then
  METHOD="TuTien.EditorTools.BuildAndroid.ValidateMenu"
elif [ "$ARM64_ONLY" -eq 1 ]; then
  # ARM64-only: dùng AAB (chuẩn Play Store) + gọi SetArm64Only() trước khi build
  MODE="aab"
  METHOD="TuTien.EditorTools.BuildAndroid.FullPipelineAabArm64FromCommandLine"
elif [ "$MODE" = "aab" ]; then
  METHOD="TuTien.EditorTools.BuildAndroid.BuildAabFromCommandLine"
elif [ "$DEV" -eq 1 ]; then
  METHOD="TuTien.EditorTools.BuildAndroid.BuildDevApkFromCommandLine"
else
  # Mặc định: FullPipeline — tự import CSV, seed content, sinh scene, rồi build.
  # Đây là điều user muốn khi nói "biến thành apk": không phải nhớ 6 bước menu.
  METHOD="TuTien.EditorTools.BuildAndroid.FullPipelineFromCommandLine"
fi

if [ "$PIPELINE" -eq 1 ] && [ "$CHECK_ONLY" -eq 0 ]; then
  METHOD="TuTien.EditorTools.BuildAndroid.FullPipelineFromCommandLine"
fi

info "Method: $METHOD"
info "Log   : $LOG_FILE"
echo

# ---------------- 4. Chạy Unity headless ----------------
set +e
"$UNITY" \
  -quit -batchmode -nographics \
  -projectPath "$PROJECT_PATH" \
  -executeMethod "$METHOD" \
  -logFile "$LOG_FILE" \
  -buildTarget Android
STATUS=$?
set -e

# ---------------- 5. Báo kết quả ----------------
echo
if [ $STATUS -ne 0 ]; then
  fail "Unity thoát với mã $STATUS — build thất bại."
  echo
  echo "  ${C_WARN}Các lỗi phổ biến:${C_END}"
  if [ -f "$LOG_FILE" ]; then
    echo "  ── 20 dòng lỗi cuối ──────────────────────────────────────"
    grep -E "error CS|Error building|Build completed with a result|Exception|Android SDK|Gradle" \
      "$LOG_FILE" | tail -20 | sed 's/^/  /' || tail -20 "$LOG_FILE" | sed 's/^/  /'
    echo "  ──────────────────────────────────────────────────────────"
    echo "  Xem toàn bộ: less $LOG_FILE"
  fi
  exit 1
fi

OUTPUT_DIR="$PROJECT_PATH/Builds/Android"
if [ -d "$OUTPUT_DIR" ]; then
  echo "  ── File đã tạo ───────────────────────────────────────────"
  ls -lh "$OUTPUT_DIR" | tail -n +2 | awk '{printf "  %-40s %s\n", $9, $5}'
  echo "  ──────────────────────────────────────────────────────────"
  echo
  ok "Build xong."
  echo
  echo "  Cài lên điện thoại (bật USB debugging):"
  echo "    adb install -r $(ls -t "$OUTPUT_DIR"/*.apk 2>/dev/null | head -1 || echo "$OUTPUT_DIR/*.apk")"
  echo
  echo "  Mở app:"
  echo "    adb shell monkey -p com.tenstudio.tutienpixel -c android.intent.category.LAUNCHER 1"
else
  warn "Unity báo thành công nhưng không thấy thư mục $OUTPUT_DIR"
  grep -E "BuildAndroid|Build completed" "$LOG_FILE" | tail -10 || true
fi
