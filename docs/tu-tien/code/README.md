# Bản đọc nhanh của source (mirror)

Thư mục này là **bản sao** của:

- `tutien/unity-project/Assets/_Project/Scripts/` (45 file runtime)
- `tutien/unity-project/Assets/_Project/Editor/` (3 file Editor)

Lý do có bản mirror: đọc code trực tiếp trên web/GitHub, không cần mở project Unity.

**Sửa code thì sửa ở `tutien/unity-project/…`** rồi copy lại:

```bash
cp -r tutien/unity-project/Assets/_Project/Scripts/. docs/tu-tien/code/
cp -r tutien/unity-project/Assets/_Project/Editor docs/tu-tien/code/Editor
```

Sơ đồ nhanh:

```
Core/        GameEnums · GameEvents · EventBus · ElementRules · GameBalance · GameManager · DebugConsole
Data/        RealmSO · SpiritRootSO · ItemSO · ManualSO · RecipeSO
Cultivation/ CultivationBalance · CultivationManager · TribulationStateMachine
Combat/      CharacterStats · FlyingSwordController · EnemyAI · LootDropper · AutoBattleController
Player/      PlayerController · PlayerStatusEffects
Input/       VirtualJoystick
Inventory/   InventorySystem
Alchemy/     AlchemySystem
UI/          HudController · SafeAreaHandler · FloatingTextPool · OfflineReportPanel · TribulationHud
             InventoryPanelUI · AlchemyPanelUI · SettingsPanelUI · ToastUI · ScreenFader · ShopPanelUI
Economy/     ShopSystem
World/       HerbPickup · ScenePortal
Effects/     ObjectPooler · UnityFxLoader · FxSpawner · CameraShaker
Save/        SaveManager
(root)       GameBootstrap
Editor/      RealmTableImporter · TuTienValidators · ContentSeeder
```
