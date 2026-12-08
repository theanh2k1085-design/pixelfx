# Bản đọc nhanh của source (mirror)

Thư mục này là **bản sao** của:

- `tutien/unity-project/Assets/_Project/Scripts/` (**49 file runtime** + 1 shader)
- `tutien/unity-project/Assets/_Project/Editor/` (**9 file** Editor)

Lý do có bản mirror: đọc code trực tiếp trên web/GitHub, không cần mở project Unity.

**Sửa code thì sửa ở `tutien/unity-project/…`** rồi copy lại:

```bash
cp -r tutien/unity-project/Assets/_Project/Scripts/. docs/tu-tien/code/
cp -r tutien/unity-project/Assets/_Project/Editor docs/tu-tien/code/Editor
```

> ⚠️ **Đừng** `rm -rf docs/tu-tien/code` trước khi copy — thư mục này còn chứa chính file
> `README.md` này (không nằm trong `Scripts/`). Dùng `cp -r` đè lên là đủ.

Sơ đồ nhanh:

```
Core/        GameEnums · GameEvents · EventBus · ElementRules · GameBalance · GameManager
             DebugConsole · QuestManager                    ← nhiệm vụ (đợt 2)
Data/        RealmSO · SpiritRootSO · ItemSO · ManualSO · RecipeSO · QuestSO
Cultivation/ CultivationBalance · CultivationManager · TribulationStateMachine
Combat/      CharacterStats · FlyingSwordController · EnemyAI · LootDropper · AutoBattleController
Player/      PlayerController · PlayerStatusEffects
Input/       VirtualJoystick
Inventory/   InventorySystem
Alchemy/     AlchemySystem
UI/          HudController · SafeAreaHandler · FloatingTextPool · OfflineReportPanel · TribulationHud
             InventoryPanelUI · AlchemyPanelUI · SettingsPanelUI · ToastUI · ScreenFader
             ShopPanelUI · QuestPanelUI · SimpleButtonTint
Economy/     ShopSystem
World/       HerbPickup · ScenePortal
Effects/     ObjectPooler · UnityFxLoader · FxSpawner · CameraShaker
Save/        SaveManager
(root)       GameBootstrap · HitFlash2D.shader (trong Effects/)
Editor/      RealmTableImporter · TuTienValidators · ContentSeeder · QuestSeeder
             PlayableSceneBuilder · BuildAndroid · AssetImportSetup · IconGenerator
             EditorDialogs
             PlayableSceneBuilder · QuestSeeder
```

## Các file Editor đáng chú ý nhất

| File | Dòng | Vì sao |
|---|---:|---|
| `Editor/PlayableSceneBuilder.cs` | 2.204 | Sinh scene chơi được bằng 1 cú bấm — thay cho 4–8 giờ dựng tay |
| `Editor/QuestSeeder.cs` | 188 | 7 nhiệm vụ tân thủ, nối chuỗi sẵn |
| `Editor/BuildAndroid.cs` | 645 | **Build APK/AAB từ menu hoặc dòng lệnh**; 16 method tĩnh (menu + CLI + CI) |
| `Editor/AssetImportSetup.cs` | 213 | Tự cấu hình import: atlas Read/Write + Point + no-nén (nếu thiếu → FX không chạy trên máy thật) |
| `Editor/IconGenerator.cs` | 344 | Vẽ 6 icon PNG bằng code + gán PlayerSettings (không cần file nguồn) |
| `Editor/EditorDialogs.cs` | 59 | Hộp thoại an toàn cho `-batchmode` (CI không bị treo/chặn) |

Đọc kèm: [`../10-nhiem-vu-va-scene.md`](../10-nhiem-vu-va-scene.md)

## Đếm file

| Nhóm | Số file |
|---|---:|
| Runtime `Scripts/` | 49 `.cs` + 1 shader |
| Shader | 1 (`HitFlash2D.shader`) |
| Editor | 9 `.cs` |
| **Tổng trong mirror** | **58 `.cs`** + 1 shader |

Tổng dòng code (runtime): **~10.110 dòng**, comment tiếng Việt trên mọi quyết định phi hiển nhiên.
