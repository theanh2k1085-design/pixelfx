# Bản đọc nhanh của source (mirror)

Thư mục này là **bản sao** của:

- `tutien/unity-project/Assets/_Project/Scripts/` (**49 file runtime** + 1 shader)
- `tutien/unity-project/Assets/_Project/Editor/` (**5 file** Editor)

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
Editor/      RealmTableImporter · TuTienValidators · ContentSeeder
             PlayableSceneBuilder · QuestSeeder
```

## Hai file Editor đáng chú ý nhất

| File | Dòng | Vì sao |
|---|---:|---|
| `Editor/PlayableSceneBuilder.cs` | ~2.100 | Sinh scene chơi được bằng 1 cú bấm — thay cho 4–8 giờ dựng tay |
| `Editor/QuestSeeder.cs` | ~186 | 7 nhiệm vụ tân thủ, nối chuỗi sẵn |

Đọc kèm: [`../10-nhiem-vu-va-scene.md`](../10-nhiem-vu-va-scene.md)

## Đếm file

| Nhóm | Số file |
|---|---:|
| Runtime `Scripts/` | 49 `.cs` |
| Shader | 1 (`HitFlash2D.shader`) |
| Editor | 5 `.cs` |
| **Tổng trong mirror** | **54 `.cs`** + 1 shader |

Tổng dòng code (runtime): **~10.110 dòng**, comment tiếng Việt trên mọi quyết định phi hiển nhiên.
