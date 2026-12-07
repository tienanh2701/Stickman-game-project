# BẢN ĐỒ SCENE & ÁNH XẠ THÀNH PHẦN (SCENE MAP)

> **Môn học:** MI4090 — Lập trình hướng đối tượng (OOP)  
> **Phụ trách tài liệu:** Thành viên 2 (TV2 — `chinhdinh2210`)  
> **Cơ sở đối chiếu:** `Assets/Scenes/`, `Assets/Prefabs/`, `Assets/Scripts/`, `Assets/StreamingAssets/` trên nhánh `main` (`40e4933`)  

---

## 1. Sơ đồ Luồng Điều hướng giữa các Scene & Panel

Trò chơi vận hành trên **3 Scene chính thức** trong Build Settings (`MainMenu.unity`, `CharacterSelectScene.unity`, `Stickman_DemoScene.unity`; file `SampleScene.unity` chỉ là scene mẫu mặc định của Unity template, không tham gia luồng chơi) kết hợp các **Persistent Managers** tồn tại xuyên suốt qua `DontDestroyOnLoad`.

```mermaid
flowchart TD
    BOOT["Khởi động Game & GameConfigLoader\n(game_balance.json)"] --> MM

    subgraph S1["Scene 1: MainMenu.unity"]
        MM["Màn hình Đăng nhập / Đăng ký\n(AuthUIController)"]
        HOME["Screen1_MainMenu\n(Menu chính + Nút Xếp hạng & Cài đặt)"]
        MODE["Screen2_ModeSelect\n(Chiến dịch / Vô tận / Luyện tập)"]
        WORLD["Screen3_WorldSelect\n(World 1 AoT / World 2 DB / World 3 Diend)"]
        STAGE["Screen4_StageSelect\n(Stage 1..4 mỗi World)"]
        SHOP["ShopPanel\n(ScrollRect 4 Vật phẩm + Trang bị Q/E)"]
        HS["HighScoreModalUI\n(Overlay Top-10 Bảng xếp hạng)"]
        SET1["SettingsModalUI\n(Overlay Âm thanh / Hiển thị / Phím tắt)"]

        MM -->|"Xác thực thành công"| HOME
        HOME --> MODE
        HOME --> SHOP
        HOME --> HS
        HOME --> SET1
        MODE -->|"Campaign"| WORLD
        WORLD --> STAGE
    end

    subgraph S2["Scene 2: CharacterSelectScene.unity"]
        CS["CharacterSelectManager\n(Chọn Goku / Eren / Diend + Xem kỹ năng)"]
    end

    subgraph S3["Scene 3: Stickman_DemoScene.unity"]
        BATTLE["Đấu trường chiến đấu\n(LevelManager + EndlessMode + TrainingMode)"]
        HUD["Battle HUD\n(PlayerVitalsHudUI, HudItemSlotsUI, CoinCounterUI, DamagePopupManager)"]
        PAUSE["PauseMenuUI + PauseUtilityBar\n(Tiếp tục / Chơi lại / Lưu trận / Tải trận / Cài đặt / Thoát)"]
        OVER["GameOverModalUI\n(Chiến thắng / Thất bại + Ghi nhận HighScore)"]
        SET2["SettingsModalUI\n(Overlay chỉnh nhanh trong trận)"]

        BATTLE --- HUD
        BATTLE -->|"Esc"| PAUSE
        PAUSE --> SET2
        PAUSE -->|"Lưu / Tải JSON"| BATTLE
        BATTLE -->|"Hoàn thành / Hết HP"| OVER
    end

    MODE -->|"Endless / Training"| CS
    STAGE -->|"Chọn màn"| CS
    CS -->|"Vào trận"| BATTLE
    CS -->|"Quay lại"| HOME
    PAUSE -->|"Về Menu"| HOME
    OVER -->|"Về Menu"| HOME
    OVER -->|"Chơi lại / Màn tiếp"| BATTLE
```

---

## 2. Bảng ánh xạ chi tiết 3 Scene chính thức

| Scene | Vai trò & Màn hình con | Script điều phối chính | Quyền sở hữu |
| :--- | :--- | :--- | :---: |
| **`Assets/Scenes/MainMenu.unity`** | Cổng vào duy nhất: Xác thực tài khoản cục bộ, Menu chính, Chọn chế độ (Campaign / Endless / Training), Chọn World (1–3) & Stage (1–4), Cửa hàng vật phẩm (4 món có cuộn dọc + trang bị Q/E), Hướng dẫn điều khiển, và 2 overlay runtime (`HighScoreModalUI`, `SettingsModalUI`). | `UIManager`, `AuthUIController`, `ShopManager`, `MenuBackgroundLoader`, `MenuNavigationHelper`, `MenuSpriteLoaderHelper`, `MainMenuHighScoreAndShopBootstrap`, `HighScoreModalUI`, `SettingsModalUI`, `InstructionsUI`, `CoinCounterUI`, `ModeCardHoverEffect`, `UIButtonJuice`, `ScrollEventForwarder` | TV2 |
| **`Assets/Scenes/CharacterSelectScene.unity`** | Chọn 1 trong 3 nhân vật điều khiển được (**Goku**, **Eren**, **Diend**), xem chân dung (`Select_Goku/Eren/Diend`), chỉ số cơ bản và bộ chiêu thức trước khi vào trận. | `CharacterSelectManager`, `MenuSpriteLoaderHelper`, `UIButtonJuice`, `AudioManager` | Chung (UI TV2 / Hero TV1) |
| **`Assets/Scenes/Stickman_DemoScene.unity`** | Scene chiến đấu hợp nhất cho cả 3 chế độ (Campaign 12 Stage, Endless Wave vô hạn, Training bất tử). Nạp nền bản đồ & parallax theo World/Stage, sinh quái/Boss/Hazard, quản lý camera Beat 'Em Up, HUD thời gian thực, Pause Menu tích hợp Save/Load JSON và Game Over Modal. | **TV1:** `LevelManager`, `StageManager`, `EndlessModeManager`, `TrainingModeManager`, `CameraFollowBeatEmUp`, `MapParallaxController`, `CampaignHazardSpawner`, `BossMinionSpawner`, `BaseCharacter` (`GokuController`, `ErenController`, `DiendController`), `EnemyBase`/`BossBase` + VFX.<br/>**TV2:** `PlayerItemController`, `GameUIManager`, `PlayerVitalsHudUI`, `HudItemSlotsUI`, `PauseMenuUI`, `GameOverModalUI`, `SettingsModalUI`, `GlassHudTheme`, `MidMatchSaveManager`, `HighScoreManager` | TV1 (Scene/Combat) + TV2 (Runtime UI/Item/Save) |

---

## 3. Các Persistent Managers xuyên Scene (`DontDestroyOnLoad`)

Tất cả các Singleton quản lý trạng thái toàn cục đều triển khai `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` để đặt lại biến tĩnh sạch khi bật **Enter Play Mode Options (Domain Reload Off)** và tự đồng bộ vòng đời không rò rỉ sự kiện:

| Manager | File mã nguồn | Chức năng chính | Dữ liệu lưu trữ |
| :--- | :--- | :--- | :--- |
| **`AccountManager`** | `Assets/Scripts/Auth/AccountManager.cs` | Đăng ký, đăng nhập (SHA-256 + salt), quản lý phiên và đồng bộ tiến trình theo từng tài khoản. | `persistentDataPath/stickman_accounts.json` + `PlayerPrefs` |
| **`CurrencyManager`** | `Assets/Scripts/Economy/CurrencyManager.cs` | Lưu trữ và cộng/trừ Xu toàn cục, phát `OnCoinsChanged(int)`. | Đồng bộ vào `AccountManager` & `PlayerPrefs` |
| **`InventoryManager`** | `Assets/Scripts/Items/InventoryManager.cs` | Adapter mỏng bọc `InventoryRuleEngine`; giữ số lượng 4 vật phẩm (trần `99`), loadout ô `Q`/`E`, chế độ dùng miễn phí trong Training; phát `OnInventoryChanged`. | `PlayerPrefs` + `GameStateDTO` |
| **`MidMatchSaveManager`** | `Assets/Scripts/Persistence/MidMatchSaveManager.cs` | Đóng gói `GameStateDTO` và khôi phục đầy đủ trạng thái trận đấu xuyên phiên thoát game. | `persistentDataPath/Saves/midmatch_<user>.json` |
| **`HighScoreManager`** | `Assets/Scripts/Persistence/HighScoreManager.cs` | Lắng nghe `LevelManager.OnStageCompleted` / `OnStageFailed`, tính điểm và gọi `HighScoreService`. | `persistentDataPath/Saves/highscores.json` |
| **`GameConfigLoader`** | `Assets/Scripts/Persistence/GameConfigLoader.cs` | Đọc và kiểm định `game_balance.json` ngoài build qua `GameConfigService`; cung cấp cấu hình cho Shop, Campaign và Endless. | `Assets/StreamingAssets/Config/game_balance.json` |
| **`GameSettingsManager`** | `Assets/Scripts/Core/GameSettingsManager.cs` | Quản lý `SettingsDataDTO` & `KeyBindingMap` (12 phím không trùng), phát sự kiện `OnAudioSettingsChanged`, `OnKeyBindingsChanged`, `OnHudSettingsChanged`. | `PlayerPrefs` |
| **`AudioManager`** | `Assets/Scripts/Audio/AudioManager.cs` | Phát BGM theo World/Boss (có fade mượt) và 56 clip BGM/SFX; lắng nghe `GameSettingsManager.OnAudioSettingsChanged` để cập nhật âm lượng/mute tức thì. | `Assets/Resources/Audio/` + Inspector Clips |

---

## 4. Danh mục Prefab & Tài nguyên Runtime chính (`Assets/Prefabs/` & `Assets/Resources/`)

### 4.1. Nhân vật người chơi (`Assets/Prefabs/Characters/` — 3 Prefab)
- `Player_Goku.prefab` (`GokuController` + `BaseCharacter` + `InputHandler` + `RageManager` + `PlayerItemController` gắn động + `KaiokenOutlineVfx`)
- `Player_Eren.prefab` (`ErenController` + `BaseCharacter` + `TitanCombatVfx`)
- `Player_Diend.prefab` (`DiendController` + `BaseCharacter` + triệu hồi `LordKivaAI.prefab`)

### 4.2. Quái vật & Boss theo 3 Thế giới (`Assets/Prefabs/Enemies/` — 17 Prefab)
| Thế giới | Quái thường (Creep / Ranged / Kamikaze) | Tinh anh (Elite) | Boss 2-Phase |
| :--- | :--- | :--- | :--- |
| **World 1 — AoT** (`World1_AoT/`) | `W1_Creep_PureTitan`, `W1_Range_BeastTitan` | `W1_Elite_FemaleTitan` | `W1_Boss_WarHammer` (`TetherBossController` + `CrystalCore`) |
| **World 2 — Dragon Ball** (`World2_DB/`) | `W2_Creep_Saibamen`, `W2_Creep_SaibamanKamikaze`, `W2_Range_FriezaSoldier` | `W2_Elite_Nappa` | `W2_Boss_Broly` (`BrolyBossController`) |
| **World 3 — Kamen Rider Diend** (`World3_Diend/`) | `W3_Creep_Shocker`, `W3_Range_Kasshin` | `W3_Elite_ShadowMoon` | `W3_Boss_MechaColossus` (`MechaBossController` + `BossPartHitbox`) |
| **Lõi dùng chung (Base/Endless)** | `Enemy_Grunt`, `Enemy_Ranger`, `Enemy_Kamikaze` | `Enemy_EliteBruiser` | `Boss_Warlord` |

### 4.3. Kỹ năng, Đạn & Hiệu ứng chiến đấu (`Assets/Prefabs/Combat/` — 22 Prefab)
- Nhóm Player: `KamehamehaBeam`, `KiBlast`, `KiExplosion`, `GenkiDama`, `ThunderSpear`, `TitanShockwave`, `ColossalStomp`, `DiendBullet`, `PiercingBeam`, `LordKivaAI`, `DarkKivaFreezeVfx`.
- Nhóm Enemy/Boss: `AOEWarningIndicator`, `BeastBoulderProjectile`, `BossGroundLaser`, `CarpetBombExplosion`, `FriezaKiBolt`, `KasshinSpearProjectile`, `NappaStormPillarVfx`, `PhantomSlashVisual`, `RockProjectile`, `ShadowCrescentWave`, `WarHammerSpikesVfx`.

### 4.4. Môi trường & Hazard (`Assets/Prefabs/Hazards/` — 14 Prefab + Tài nguyên bổ sung)
- World 1: `Hazard_AncientStonePillar`, `Hazard_FallingBoulderSpawner`, `Hazard_GunpowderBarrel`, `Hazard_RollingCart`, `Hazard_TitanSmoke`, `Hazard_WallCannon`, `Hazard_WoodenEaves`.
- World 2: `Hazard_FloatingRock`, `Hazard_GravityZone`, `Hazard_KiGeyser`.
- World 3: `Hazard_AuroraPortalPair`, `Hazard_CyberPlatform`, `Hazard_EmpTerminal`, `Hazard_LowLaserTurret`.
- Tương tác Nộ runtime: `RageTreasureChestInteractable` sử dụng sprite tại `Assets/Resources/Hazards/Hazard_RageChest_{Closed,Open}.png`.

### 4.5. Dữ liệu Vật phẩm, VFX & Cấu hình ngoài build (TV2)
- ScriptableObject vật phẩm (`Assets/Resources/Items/`): `SenzuBeanSO.asset`, `SpinalFluidSO.asset`, `UltraDivineWaterSO.asset`, `RageElixirSO.asset`.
- Sprite bổ sung ngoài khóa R3 (`Assets/Resources/Items/`): `Icon_RageElixir.png`, `VFX_RageElixir_0..3.png`, và bộ VFX 4 khung hình mới trong `Assets/Resources/Items/VfxExtras/` (`VFX_SenzuHeal_0..3`, `VFX_SpinalRibcage_0..3`, `VFX_UltraWater_0..3`).
- Cấu hình cân bằng ngoài build: `Assets/StreamingAssets/Config/game_balance.json` (4 `shopItems` + 12 `levels`).
