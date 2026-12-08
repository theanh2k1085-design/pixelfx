# Phần 6 — Quản lý, build & phát hành qua GitHub *(phần suy luận)*

> Chương này được suy luận từ yêu cầu "quản lý/build/phát hành thông qua GitHub".
> Nếu bạn có ý định khác cho Phần 6, báo lại để viết lại.

Mục tiêu: một repo duy nhất trả lời được 3 câu hỏi mỗi ngày: **game đang ở đâu, build mới nhất là gì,
ai cần test cái gì** — với tối thiểu nghi thức cho solo dev.

---

## 1. Cấu trúc repo game (khuyến nghị: repo riêng, không lẫn với pixelfx)

```
cultivation-game/                  # repo game trên GitHub
├── game/                          # project.godot + content/ + assets/ + scripts/ (Phần 4)
├── docs/                          # 7 tài liệu thiết kế này (copy hoặc link)
├── tools/
│   ├── validate_content.gd        # check JSON schema/id — chạy trong CI
│   └── export_sheets.mjs          # kéo sprite sheet từ pixelfx (xem §6)
├── .github/
│   ├── workflows/build.yml        # build Android (§3)
│   └── ISSUE_TEMPLATE/            # bug, content idea, art request
├── export_presets.cfg             # Android preset (commit; keystore KHÔNG commit)
└── CHANGELOG.md
```

**Repo pixelfx này** đóng vai trò *studio VFX độc lập*: giữ lịch sử effect, render `--sheet`
khi cần, copy kết quả sang repo game (hoặc submodule/CI fetch). Giữ tách rời: lịch sử VFX không
làm phình repo game.

## 2. Git workflow cho solo dev (nghi thức tối thiểu)

- **Trunk-based**: `main` luôn chơi được; nhánh feature nhỏ ≤ 2 ngày; squash merge.
- **Conventional Commits**: `feat:`, `fix:`, `art:`, `data:`, `perf:`, `ci:` — để tự sinh changelog.
- **Milestone = mốc roadmap** (M0–M4, [Phần 7](07-research-roadmap.md)); Issue = 1 việc ≤ 2 ngày.
- **Labels**: `bug`, `art`, `design`, `perf`, `content`, `spike`. Board 4 cột: Inbox → Doing →
  Review (tự review bằng checklist) → Done.
- **Decision log**: file `docs/DECISIONS.md`, mỗi quyết định 5 dòng (Bối cảnh / Quyết định / Lý do /
  Hệ quả / Ngày) — cứu tinh khi 6 tháng sau quên vì sao không làm mode 3D.
- **Tag**: `v0.1.0-spike`, `v0.2.0-m1`… (semver + hậu tố mốc) → trigger release build.

## 3. CI/CD — GitHub Actions build Android

```yaml
# .github/workflows/build.yml
name: build
on:
  push: { branches: [main] }
  pull_request:
  push: { tags: ["v*"] }

jobs:
  validate-and-build:
    runs-on: ubuntu-latest
    container: barichello/godot-ci:4.4      # image có sẵn godot + android sdk
    steps:
      - uses: actions/checkout@v4

      - name: Validate content (JSON schema, id)
        run: godot --headless -s tools/validate_content.gd

      - name: Import assets
        run: godot --headless --import game/project.godot

      - name: Unit tests (GUT / GdUnit4)
        run: godot --headless -s addons/gut/gut_cmdln.gd -gdir=res://tests -gexit

      - name: Setup keystore (chỉ khi có tag)
        if: startsWith(github.ref, 'refs/tags/')
        run: |
          echo "$ANDROID_KEYSTORE_B64" | base64 -d > /tmp/release.keystore
        env: { ANDROID_KEYSTORE_B64: "${{ secrets.ANDROID_KEYSTORE_B64 }}" }

      - name: Export APK (debug, mọi push)
        run: godot --headless --export-debug "Android" build/game-debug.apk --path game

      - name: Export AAB (release, khi tag)
        if: startsWith(github.ref, 'refs/tags/')
        run: godot --headless --export-release "Android" build/game-release.aab --path game

      - uses: actions/upload-artifact@v4
        with: { name: android-build, path: build/ }

  release:
    if: startsWith(github.ref, 'refs/tags/')
    needs: validate-and-build
    runs-on: ubuntu-latest
    permissions: { contents: write }
    steps:
      - uses: actions/download-artifact@v4
      - uses: softprops/action-gh-release@v2
        with:
          files: android-build/game-release.aab
          generate_release_notes: true
```

**Secrets cần cấu hình** (Settings → Secrets and variables → Actions — *không bao giờ commit
keystore*):

| Secret | Nội dung |
|---|---|
| `ANDROID_KEYSTORE_B64` | keystore release (base64) |
| `ANDROID_KEYSTORE_USER` / `ANDROID_KEYSTORE_PASSWORD` | alias + mật khẩu (đặt trong export_presets.cfg qua biến env) |

**Chuỗi giá trị của CI**: mỗi push → content validate + test + APK debug tải về cài thẳng máy;
mỗi tag `v*` → AAB + GitHub Release với ghi chú tự sinh. Không có bước "build tay trên máy dev".

## 4. Phát hành & phân phối

| Giai đoạn | Kênh | Việc cần làm |
|---|---|---|
| Dev nội bộ | Artifact APK từ mỗi run CI | Cài qua adb/cài trực tiếp |
| Playtest (bạn bè, cộng đồng) | **GitHub Releases** APK (pre-release) hoặc Firebase App Distribution | Feedback qua Issue template |
| Early Access | Google Play **Internal testing → Closed testing** (AAB) | Trang Play: ảnh chụp từ postcard scene (Phần 1) |
| Chính thức | Google Play Production + GitHub Release | CHANGELOG.md đầy đủ, tag version khớp `versionCode` |

- `versionCode` đặt bằng số build của GitHub Actions (`run_number`), `versionName` = git tag —
  tự động, không nhớ tay.
- Trang GitHub repo = trang devlog: mỗi milestone 1 Release + 1 bài ngắn kèm GIF render từ pixelfx
  (`node tools/render.mjs <id> --gif`) — marketing 0 đồng cho game indie.

## 5. QA & issue lifecycle

- **Smoke checklist** (dán vào PR template): build cài được · vào game trong 15 s · đi lại 2 phút
  không crash · save/load được · benchmark không tụt dưới baseline (Phần 5).
- Bug report template: thiết bị / Android version / tier / video 10 s / save file đính kèm
  (save JSON text — lợi ích của [Phần 4](04-gameplay-data-driven.md)).
- "Nghĩa vụ" tuần (thứ 2): lọc Inbox issues, chọn 3 việc cho tuần, cập nhật board. Thứ 6: tag
  `v0.x.y` nếu tuần có gì mới → Release tự động.

## 6. Kết nối với repo pixelfx (VFX pipeline)

```bash
# bên repo pixelfx
node tools/render.mjs arcane/rune-circle --sheet --opts '{"palette":["#102","#215","#43a","#8cf","#fff"]}'
# → records/arcane/rune-circle/sheet.png + sheet.json
# copy vào cultivation-game/game/assets/vfx/rune_circle/ (commit thường — PNG nhỏ)
```

Quy ước: VFX đổi palette theo hệ (lam cho thủy, vàng cho kim…) bằng `--opts` — thống nhất
bảng màu VFX với bảng màu mùa của [Phần 1](01-art-lighting.md). Có thể viết `tools/export_sheets.mjs`
chạy batch 1 danh sách effect chuẩn bị cho milestone.

## 7. Hành động kế tiếp

1. Tạo repo game, đẩy skeleton `game/ + tools/ + .github/workflows/build.yml` (chưa cần nội dung).
2. Cấu hình secrets keystore (tự sinh keystore bằng `keytool` trên máy dev, upload base64).
3. Chạy thử pipeline: 1 commit → APK artifact; 1 tag thử → Release. Xong coi như hạ tầng M0 xong.
4. Tạo 3 Issue template + board 4 cột + milestone M0–M4.
