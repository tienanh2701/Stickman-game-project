# TỪ ĐIỂN DỮ LIỆU & BẤT BIẾN MIỀN (DATA DICTIONARY)

> **Môn học:** MI4090 — Lập trình hướng đối tượng (OOP)  
> **Phụ trách tài liệu:** Thành viên 2 (TV2 — `chinhdinh2210`)  
> **Cơ sở đối chiếu:** `Assets/CorePure/Entities/`, `Assets/CorePure/Settings/`, `Assets/Scripts/Items/`, `Assets/Scripts/Auth/` trên nhánh `main` (`40e4933`)  

---

## 1. Quy ước chung về Bất biến Miền (Domain Invariants)

Mọi thực thể và DTO trong tầng lõi `Stickman.CorePure` (`noEngineReferences: true`) đều tuân thủ nguyên tắc **Fail-Fast** hoặc **Sanitize có kiểm soát**:
- Lỗi dữ liệu biên ngoài (JSON Save hỏng, Config sai miền, Giao dịch trái luật) phải ném ngoại lệ miền kế thừa `StickmanGameException` (`SaveCorruptedException`, `InvalidGameConfigException`, `InvalidPurchaseException`, `InvalidCombatStateException`).
- Mọi giá trị số thực `float` đầu vào cho chỉ số chiến đấu / buff / xếp hạng đều kiểm tra chặn `float.IsNaN`, `float.IsInfinity` và biên âm.

---

## 2. Nhóm DTO Lưu trữ, Cấu hình & Xếp hạng (TV2 — `CorePure/Entities/DTOs`)

### 2.1. `GameStateDTO` (`GameStateDTO.cs`)
Snapshot toàn bộ trạng thái trận đấu giữa hai phân hệ TV1 & TV2 phục vụ Save/Load xuyên phiên (`Saves/midmatch_<username>.json`).

| Thuộc tính | Kiểu dữ liệu | Mặc định | Ý nghĩa | Bất biến miền (`Validate()`) |
| :--- | :--- | :--- | :--- | :--- |
| `schemaVersion` | `int` | `1` | Phiên bản lược đồ dữ liệu lưu. | `schemaVersion > 0` (sai -> `SaveCorruptedException`). |
| `accountUsername` | `string` | `""` | Tên tài khoản sở hữu bản lưu. | Không `null`; dùng `"guest"` nếu chưa đăng nhập. |
| `gameMode` | `int` | `0` | Chế độ chơi (`0=Campaign`, `1=Endless`, `2=Training`). | `gameMode ∈ {0, 1, 2}`. |
| `worldIndex` | `int` | `1` | Thế giới hiện tại (`1..3`). | `worldIndex >= 1` (sai -> `SaveCorruptedException`). |
| `stageIndex` | `int` | `1` | Màn chơi trong thế giới (`1..4`). | `stageIndex >= 1` (sai -> `SaveCorruptedException`). |
| `currentWaveIndex` | `int` | `1` | Wave hiện tại (1-based). | `currentWaveIndex >= 1` (sai -> `SaveCorruptedException`). |
| `playerCharacterIndex` | `int` | `0` | Nhân vật (`0=Goku`, `1=Eren`, `2=Diend`). | `0 <= playerCharacterIndex <= 2`. |
| `playerHp` | `float` | `100f` | Máu hiện tại của người chơi. | `0 <= playerHp <= playerMaxHp` (sai -> `SaveCorruptedException`). |
| `playerMaxHp` | `float` | `100f` | Máu tối đa của người chơi. | `playerMaxHp > 0` (sai -> `SaveCorruptedException`). |
| `playerPosX`, `playerPosY` | `float` | `0f`, `-2.5f` | Tọa độ vị trí nhân vật trong đấu trường. | Hữu hạn (`!NaN`, `!Infinity`); kẹp biên map khi khôi phục. |
| `playerRage` | `float` | `0f` | Điểm Nộ hiện tại. | `playerRage >= 0` (kẹp trần `MaxRage = 30` khi nạp). |
| `isTransformed` | `bool` | `false` | Nhân vật đang ở trạng thái Biến hình hay không. | Khôi phục hình thái biến hình nếu `true`. |
| `virtualShieldHp` | `float` | `0f` | Lượng giáp ảo còn lại (từ Dịch Tủy Titan). | `virtualShieldHp >= 0` (sai -> `SaveCorruptedException`). |
| `activeEnemies` | `List<EnemySnapshotDTO>` | `[]` | Danh sách quái thường và Boss còn sống lúc lưu. | Không `null`; mỗi phần tử chứa HP/vị trí/phase hợp lệ. |
| `coins` | `int` | `0` | Số dư Xu tại thời điểm lưu. | `coins >= 0` (sai -> `SaveCorruptedException`). |
| `senzuCount`, `spinalFluidCount`, `ultraWaterCount` | `int` | `0` | Số lượng 3 vật phẩm cơ bản trong kho. | Mỗi giá trị `>= 0` (kẹp trần `99` trong `InventoryRuleEngine`). |
| `extraItemCounts` | `List<ItemCountEntryDTO>` | `[]` | Số lượng vật phẩm mở rộng (ví dụ `RageElixir = 4`). | `itemTypeId > 0`, `0 <= count <= 99`. |
| `equippedSlotQ`, `equippedSlotE` | `int` | `1`, `2` | Mã `ConsumableItemType` gắn vào phím `Q` / `E`. | Thuộc tập mã vật phẩm hợp lệ (`0..4`). |
| `activeBuffs` | `List<BuffSnapshotDTO>` | `[]` | Danh sách các buff Decorator đang còn hiệu lực. | Mỗi `buffId` không rỗng, `remainingSeconds > 0`. |
| `score` | `int` | `0` | Điểm số hiện tại của trận đấu. | `score >= 0` (sai -> `SaveCorruptedException`). |
| `elapsedSeconds` | `float` | `0f` | Thời gian đã trôi qua tính bằng giây. | `elapsedSeconds >= 0`, hữu hạn. |
| `savedAtUtc` | `string` | `""` | Mốc thời gian ISO-8601 UTC từ `IGameClock`. | Không rỗng / khoảng trắng (sai -> `SaveCorruptedException`). |

### 2.2. `EnemySnapshotDTO`, `BuffSnapshotDTO` & `ItemCountEntryDTO`

| Thực thể | Thuộc tính & Kiểu | Ý nghĩa | Bất biến miền |
| :--- | :--- | :--- | :--- |
| **`EnemySnapshotDTO`** | `enemyId: string`, `hp: float`, `maxHp: float`, `posX: float`, `posY: float`, `phase: int`, `isEnraged: bool` | Trạng thái 1 quái vật hoặc Boss đang sống khi lưu trận. | `enemyId` không rỗng; `maxHp > 0`; `0 < hp <= maxHp`; `phase >= 1`. |
| **`BuffSnapshotDTO`** | `buffId: string`, `remainingSeconds: float`, `remainingShield: float` | Trạng thái 1 buff trong `BuffStackResolver` để tuần tự hóa. | `buffId` không rỗng; `remainingSeconds > 0`; `remainingShield >= 0`. |
| **`ItemCountEntryDTO`** | `itemTypeId: int`, `count: int` | Cặp mã vật phẩm mở rộng và số lượng sở hữu (hỗ trợ OCP cho item thứ 4+). | `itemTypeId > 0`; `0 <= count <= 99`. |

### 2.3. `GameBalanceConfigDTO`, `ShopItemBalanceDTO` & `LevelBalanceDTO`
Cấu hình cân bằng ngoài build đọc từ `Assets/StreamingAssets/Config/game_balance.json` qua `GameConfigService.ParseAndValidate(...)`.

| Thực thể | Thuộc tính & Kiểu | Mặc định / Chuẩn | Bất biến miền (`Validate()` & `GameConfigService.ValidateFull()`) |
| :--- | :--- | :--- | :--- |
| **`GameBalanceConfigDTO`** | `version: int` | `1` | `version > 0` (sai -> `InvalidGameConfigException`). |
| | `playerBaseMaxHp: float` | `100f` | `playerBaseMaxHp > 0` (sai -> `InvalidGameConfigException`). |
| | `maxRage: int` | `30` | `maxRage > 0` (sai -> `InvalidGameConfigException`). |
| | `blockDamageMultiplier: float` | `0.2f` | `0 <= blockDamageMultiplier <= 1` (sai -> `InvalidGameConfigException`). |
| | `endlessWaveHpGrowth: float` | `0.03f` | `endlessWaveHpGrowth >= 0` (sai -> `InvalidGameConfigException`). |
| | `endlessMaxDamageMultiplier: float` | `1.75f` | `endlessMaxDamageMultiplier >= 1` (sai -> `InvalidGameConfigException`). |
| | `shopItems: List<ShopItemBalanceDTO>` | 4 món (`30/60/50/40` Xu) | Mỗi phần tử không `null` và thỏa bất biến `ShopItemBalanceDTO`. |
| | `levels: List<LevelBalanceDTO>` | 12 màn (`W1-S1 .. W3-S4`) | Mỗi phần tử không `null` và thỏa bất biến `LevelBalanceDTO`. |
| **`ShopItemBalanceDTO`** | `itemTypeId: int`, `itemName: string`, `price: int`, `healAmount: float`, `buffDuration: float`, `shieldAmount: float`, `reflectDamage: float`, `damageMultiplier: float`, `speedMultiplier: float`, `ragePerSecond: float` | `damageMultiplier = 1f`, `speedMultiplier = 1f` | `itemTypeId > 0`; `price >= 0`; `damageMultiplier > 0`; `speedMultiplier > 0`. |
| **`LevelBalanceDTO`** | `worldIndex: int`, `stageIndex: int`, `enemyHpMultiplier: float`, `enemyDamageMultiplier: float`, `bonusClearCoins: int` | `1.00 .. 1.85` HP, `1.00 .. 1.55` DMG, `20 .. 100` Xu | `worldIndex >= 1`; `stageIndex >= 1`; `enemyHpMultiplier > 0`; `enemyDamageMultiplier > 0`; `bonusClearCoins >= 0`. |

### 2.4. `HighScoreEntryDTO` (`HighScoreEntryDTO.cs`)

| Thuộc tính | Kiểu | Mặc định | Ý nghĩa | Bất biến miền (`HighScoreRanker.RankTopK`) |
| :--- | :--- | :--- | :--- | :--- |
| `username` | `string` | `""` | Tên tài khoản đạt điểm. | Rỗng/khoảng trắng được chuẩn hóa thành `"Guest"`. |
| `gameMode` | `int` | `0` | Chế độ chơi (`0=Campaign`, `1=Endless`). | Dùng ghép khóa khử trùng `username|gameMode`. |
| `worldOrWaveReached` | `int` | `1` | Màn hoặc Wave cao nhất đạt được. | Chuẩn hóa `>= 1` (`Math.Max(1, value)`). |
| `score` | `int` | `0` | Tổng điểm quy đổi. | `score >= 0` (bản ghi âm bị loại bỏ). |
| `clearTimeSeconds` | `float` | `0f` | Thời gian hoàn thành/sinh tồn (giây). | Hữu hạn và `>= 0` (`NaN`/`Infinity`/`< 0` bị loại bỏ). |
| `achievedAtUtc` | `string` | `""` | Mốc thời gian ghi nhận ISO-8601 UTC. | Không `null`. |

---

## 3. Nhóm DTO Vật phẩm, Chỉ số & AI (TV1 & TV2 — `CorePure/Entities`)

### 3.1. `ItemUseContext` & `ItemEffectResult` (`IItemEffect` Strategy)

| Thực thể | Thuộc tính & Kiểu | Ý nghĩa | Bất biến miền |
| :--- | :--- | :--- | :--- |
| **`ItemUseContext`** (`struct`) | `CurrentHp: float`, `MaxHp: float`, `CurrentRage: float`, `MaxRage: float`, `QuantityOwned: int`, `IsPlayerDead: bool`, `HasActiveSpinalBuff: bool`, `HasActiveUltraWaterBuff: bool` | Ngữ cảnh đầu vào bất biến theo giá trị cho chiến lược `IItemEffect.CanApply` / `ApplyEffect`. | `CanApply` chỉ cho phép khi `!IsPlayerDead && QuantityOwned > 0` (và với `SenzuBean`: `CurrentHp < MaxHp`). |
| **`ItemEffectResult`** (`struct`) | `Applied: bool`, `HealAmount: float`, `RageDelta: float`, `ShieldAmount: float`, `ReflectDamage: float`, `BuffDuration: float`, `DamageMultiplier: float`, `SpeedMultiplier: float`, `RagePerSecond: float`, `ClearNegativeEffects: bool`, `FeedbackMessage: string` | Kết quả đầu ra thuần C# sau khi thực thi chiến lược vật phẩm. | Khi bị từ chối (`ItemEffectResult.Rejected(reason)`): `Applied = false`, `DamageMultiplier = 1f`, `SpeedMultiplier = 1f`, mọi lượng cộng `= 0`. |

### 3.2. `BaseStatSource` (`Assets/CorePure/Entities/Combat/BaseStatSource.cs`) & `DefaultStatSource`

| Thuộc tính (`IStatSource`) | Kiểu | Mặc định (`Default`) | Ý nghĩa | Bất biến miền (Sanitization) |
| :--- | :--- | :---: | :--- | :--- |
| `AttackDamageMultiplier` | `float` | `1f` | Hệ số nhân sát thương đầu ra. | `> 0` và hữu hạn; nếu `<= 0` / `NaN` / `Infinity` -> rơi về `1f`. |
| `MoveSpeedMultiplier` | `float` | `1f` | Hệ số nhân tốc độ di chuyển. | `> 0` và hữu hạn; nếu `<= 0` / `NaN` / `Infinity` -> rơi về `1f`. |
| `MaxShieldCapacity` | `float` | `0f` | Dung lượng giáp ảo cộng thêm. | `>= 0` và hữu hạn; âm/`NaN`/`Infinity` -> kẹp về `0f`. |
| `DamageReflectAmount` | `float` | `0f` | Sát thương phản lại kẻ tấn công. | `>= 0` và hữu hạn; âm/`NaN`/`Infinity` -> kẹp về `0f`. |
| `RagePerSecondBonus` | `float` | `0f` | Tốc độ hồi Nộ cộng thêm mỗi giây. | `>= 0` và hữu hạn; âm/`NaN`/`Infinity` -> kẹp về `0f`. |

### 3.3. `EnemyAIContext`, `EnemyBlueprint`, `AIActionDecision` & `AIActionType` (Phân hệ TV1)

| Thực thể | Thuộc tính chính | Ý nghĩa & Bất biến miền |
| :--- | :--- | :--- |
| **`EnemyAIContext`** (`struct`) | `EnemyX`, `EnemyY`, `PlayerX`, `PlayerY`, `EnemyHp`, `EnemyMaxHp`, `EnemyRage`, `AttackRange`, `PreferredRange`, `FleeRange`, `AttackCooldownRemaining`, `IsPlayerDead`, `IsPlayerAttacking`, `LightHitsReceivedInWindow`, `DeltaTime`, `DifficultyLevel` | Dữ liệu đầu vào thuần C# cho `IAIStrategy.ComputeAction`; `EnemyMaxHp > 0`, `DeltaTime >= 0`, `DifficultyLevel >= 1`. |
| **`EnemyBlueprint`** (`class`) | `enemyId`, `worldIndex`, `strategyId`, `maxHealth`, `attackDamage`, `heavyAttackDamage`, `moveSpeed`, `attackCooldown`, `hasSuperArmor`, `isBoss`, `healthMultiplier = 1f`, `damageMultiplier = 1f` | Bản thiết kế thông số quái do `WorldEnemyFactory` sinh ra; `worldIndex ∈ {1,2,3}`, mọi hệ số `> 0`. |
| **`AIActionDecision`** (`struct`) | `ActionType: AIActionType`, `MoveDirectionX: float`, `ShouldFacePlayer: bool`, `ShouldActivateShield: bool` | Quyết định hành vi trả về bởi chiến lược AI; `MoveDirectionX ∈ [-1, 1]`. |
| **`AIActionType`** (`enum`) | `Idle=0`, `MoveTowardPlayer=1`, `MoveAwayFromPlayer=2`, `LightAttack=3`, `HeavyAttack=4`, `RangedVolley=5`, `ParryCounter=6`, `TeleportBehind=7`, `Detonate=8`, `SpecialPhase=9` | 10 trạng thái hành động rời rạc của hệ thống AI Strategy. |

---

## 4. Nhóm Cài đặt & Gán phím (`Assets/CorePure/Settings/`)

### 4.1. `SettingsDataDTO` & `KeyBindingMap`

| Thực thể | Thuộc tính & Kiểu | Mặc định | Bất biến miền (`Sanitize()` & `ValidateAndSanitize()`) |
| :--- | :--- | :--- | :--- |
| **`SettingsDataDTO`** | `MasterVolume`, `BgmVolume`, `SfxVolume` (`float`) | `1f`, `0.70f`, `1f` | Kẹp chặt trong `[0, 1]`. `EffectiveBgmVolume = (MasterMuted || BgmMuted) ? 0 : MasterVolume * BgmVolume`. |
| | `MasterMuted`, `BgmMuted`, `SfxMuted` (`bool`) | `false` | Tắt tiếng độc lập theo từng kênh mà không làm mất giá trị thanh trượt. |
| | `Fullscreen: bool`, `ResolutionIndex: int`, `VSyncEnabled: bool`, `TargetFps: int` | `true`, `0` (`1920x1080`), `true`, `60` | `ResolutionIndex ∈ {0, 1, 2}`; `TargetFps ∈ {60, 120, -1}`. |
| | `ScreenShakeEnabled: bool`, `ScreenShakeIntensity: float`, `ShowDamagePopups: bool`, `ShowHitSparks: bool`, `ShowControlsHint: bool` | `true`, `1f`, `true`, `true`, `true` | `ScreenShakeIntensity ∈ [0, 1]`; `EffectiveScreenShakeScale = ScreenShakeEnabled ? ScreenShakeIntensity : 0`. |
| | `DoubleTapThreshold: float` | `0.25f` | Kẹp chặt trong `[0.15f, 0.40f]`. |
| | `ControlPreset: ControlPresetId`, `AutoSwapOnConflict: bool`, `KeyBindings: KeyBindingMap` | `DefaultWasd`, `false`, 12 phím chuẩn | Tự động đồng bộ `ControlPreset = KeyBindings.DetectPreset()`. |
| **`KeyBindingMap`** | 12 hành động `GameInputAction` (`MoveLeft=0 .. Pause=11`) | Preset WASD (`A/D/W/Space/J/U/I/O/K/Q/E/Escape`) | **Bất biến đơn ánh (0 phím trùng):** `HasAnyDuplicate() == false`; `Pause` khóa cố định phím `Escape` (`27`); phím `Escape` không được gán cho 11 hành động chiến đấu; CSV lỗi/trùng tự khôi phục 12 phím phân biệt qua `ValidateAndSanitize()`. |

---

## 5. Nhóm Thực thể Unity Scripts (TV2 — `ConsumableItemSO` & `UserAccountRecord`)

### 5.1. `ConsumableItemSO` (`Assets/Scripts/Items/ConsumableItemSO.cs`)
`ScriptableObject` mô tả cấu hình và tài nguyên hình ảnh cho 4 loại vật phẩm (`SenzuBean=1`, `SpinalFluid=2`, `UltraDivineWater=3`, `RageElixir=4`).

| Thuộc tính | Kiểu | Bất biến & Giá trị chuẩn 4 vật phẩm |
| :--- | :--- | :--- |
| `itemType` | `ConsumableItemType` | `1 = SenzuBean`, `2 = SpinalFluid`, `3 = UltraDivineWater`, `4 = RageElixir`. |
| `itemName` | `string` | `"Đậu Thần"`, `"Dịch Tủy Titan"`, `"Nước Siêu Thần"`, `"Tinh Chất Cuồng Nộ"`. |
| `price` | `int` | `>= 0` (chuẩn: `30`, `60`, `50`, `40` Xu; đồng bộ `game_balance.json`). |
| `icon`, `vfxFrames`, `vfxFps` | `Sprite`, `Sprite[]`, `float` | `vfxFps = 8f`; mỗi vật phẩm có 4 khung VFX (`0..3`), `RageElixir` dùng sprite tại `Resources/Items/` để giữ khóa tài sản R3. |
| `healAmount`, `instantRageAmount` | `float` | `>= 0` (`SenzuBean: +10 HP`, `RageElixir: +5 Rage tức thì`). |
| `buffDuration`, `shieldAmount`, `reflectDamage` | `float` | `>= 0` (`SpinalFluid: 30s, +40 Shield, 5 Reflect`). |
| `damageMultiplier`, `speedMultiplier`, `ragePerSecond` | `float` | `damageMultiplier > 0`, `speedMultiplier > 0`, `ragePerSecond >= 0` (`UltraDivineWater: 60s, x1.5 DMG, x1.3 SPD, +2 Rage/s`; `RageElixir: 20s, +3 Rage/s`). |

### 5.2. `UserAccountRecord` & `AccountSaveDatabase` (`Assets/Scripts/Auth/AccountDataModels.cs`)

| Thuộc tính | Kiểu | Mặc định | Bất biến miền (`AccountManager`) |
| :--- | :--- | :---: | :--- |
| `username` | `string` | *(bắt buộc)* | Độ dài `3..20` ký tự hợp lệ, duy nhất (không phân biệt hoa/thường) trong `AccountSaveDatabase.accounts`. |
| `saltBase64`, `passwordHashHex` | `string` | *(sinh khi đăng ký)* | Salt ngẫu nhiên `16 byte` (`Base64`), mật khẩu gốc `>= 4` ký tự không lưu dạng rõ mà băm SHA-256 (`Hex`). |
| `createdAtUtc`, `lastLoginUtc` | `string` | ISO-8601 UTC | Dấu thời gian tạo và đăng nhập gần nhất. |
| `coins`, `senzuCount`, `spinalFluidCount`, `ultraWaterCount` | `int` | `0` | Mọi giá trị được chuẩn hóa `>= 0` (kho vật phẩm kẹp trần `99`). |
| `equippedSlotQ`, `equippedSlotE` | `int` | `1`, `2` | Chuẩn hóa về mã `ConsumableItemType` hợp lệ (`ValidateConsumableRaw`). |
| `unlockedStage` | `int` | `1` | `unlockedStage >= 1`. |
| `selectedCharacter`, `selectedWorld`, `selectedStageIndex`, `selectedGameMode` | `int` | `0` | `selectedCharacter ∈ [0,2]`, `selectedWorld ∈ [0,2]`, `selectedStageIndex >= 0`, `selectedGameMode ∈ [0,2]`. |
