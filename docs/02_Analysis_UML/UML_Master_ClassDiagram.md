# SƠ ĐỒ LỚP TỔNG THỂ (MASTER UML CLASS DIAGRAM) & KIẾN TRÚC 3 TẦNG

> **Môn học:** MI4090 — Lập trình hướng đối tượng (OOP)  
> **Phụ trách tài liệu:** Thành viên 2 (TV2 — `chinhdinh2210`)  
> **Phạm vi:** Hợp nhất toàn hệ thống TV1 + TV2 (**41 lớp & giao diện**, thể hiện đầy đủ **6 loại quan hệ UML chuẩn**)  
> **Cơ sở đối chiếu:** Mã nguồn thực tế nhánh `main` (`40e4933`)  

---

## 1. Kiến trúc 3 tầng & Ranh giới Assembly Definition

Hệ thống **MULTI-DIMENSIONS STICKMAN** tách biệt hoàn toàn logic miền khỏi Unity Engine thông qua `Assets/CorePure/Stickman.CorePure.asmdef` với cờ **`"noEngineReferences": true`** (được kiểm tra tự động: **0 dòng `using UnityEngine;` / `using UnityEditor;`** trên toàn bộ `Assets/CorePure/` và `Assets/Tests/CoreUnit/`).

```mermaid
flowchart LR
    subgraph L1["Tầng 1: Presentation & Unity Adapters (Assembly-CSharp)"]
        BC["BaseCharacter (TV1)"]
        IH["InputHandler : IInputProvider (TV1)"]
        EB["EnemyBase / BossBase (TV1)"]
        PIC["PlayerItemController (TV2)"]
        SHOP["ShopManager / InventoryManager (TV2)"]
        PAUSE["PauseMenuUI / HighScoreModalUI / SettingsModalUI (TV2)"]
        AM["AudioManager & GameSettingsManager"]
    end

    subgraph L2["Tầng 2: Pure C# Domain Core (Stickman.CorePure — 0 UnityEngine)"]
        IF["7 Frozen DIP Interfaces\n(IInputProvider, IStatSource, IItemEffect,\nIAIStrategy, IEnemyFactory, ISaveStorage, IAudioService)"]
        COMBAT["TV1 Combat & AI Core\n(BaseStatSource, DamageCalculator, RageRuleEngine,\nCombatRuleGuard, AIStrategyRegistry, WorldEnemyFactory)"]
        TV2CORE["TV2 Patterns & Rules Core\n(StatDecoratorBase + 3 Decorators, BuffStackResolver,\nItemEffectRegistry + 4 Effects, ShopRuleEngine,\nInventoryRuleEngine, MidMatchSaveService, HighScoreRanker)"]
        EXC["StickmanGameException Hierarchy\n(4 Domain Exceptions)"]
    end

    subgraph L3["Tầng 3: Infrastructure & Persistence (Assembly-CSharp)"]
        FILE["FileJsonSaveStorage : ISaveStorage"]
        CFG["GameConfigLoader -> game_balance.json"]
        ACC["AccountManager -> stickman_accounts.json"]
    end

    IH --> IF
    BC --> COMBAT
    EB --> COMBAT
    PIC --> TV2CORE
    PIC -->|"SetStatSource(IStatSource)"| BC
    SHOP --> TV2CORE
    PAUSE --> TV2CORE
    TV2CORE -->|"DIP: ISaveStorage"| FILE
    CFG --> TV2CORE
    ACC --> EXC
    TV2CORE --> EXC
    COMBAT --> EXC
    AM -.->|"Observer (+= / -=)"| PAUSE
```

---

## 2. Sơ đồ Lớp Tổng thể Duy nhất (Master UML Class Diagram — 41 Lớp & Giao diện, Đủ 6 Quan hệ UML)

Sơ đồ dưới đây hợp nhất đầy đủ 4 khối kiến trúc của cả TV1 và TV2, thể hiện trọn vẹn 6 quan hệ UML:
1. **Kế thừa (`<|--` — Inheritance):** Cây `StickmanGameException`, cây `StatDecoratorBase`, cây `EnemyBase` / `BossBase`.
2. **Hiện thực (`<|..` — Realization):** Các lớp cụ thể cài đặt 7 giao diện DIP đóng băng (`IInputProvider`, `IStatSource`, `IItemEffect`, `IAIStrategy`, `IEnemyFactory`, `ISaveStorage`, `IAudioService`).
3. **Hợp thành (`*--` — Composition):** `PlayerItemController` sở hữu trọn vòng đời `BuffStackResolver` và `ItemEffectRegistry`; `ShopManager` sở hữu `ShopRuleEngine`; `InventoryManager` sở hữu `InventoryRuleEngine`; `BaseCharacter` sở hữu `RageRuleEngine` (qua `RageManager`).
4. **Tụ hợp (`o--` — Aggregation):** `BaseCharacter` giữ tham chiếu `IInputProvider` và `IStatSource`; `StatDecoratorBase` bọc `IStatSource`; `ItemEffectRegistry` quản lý tập `IItemEffect`; `MidMatchSaveService` và `HighScoreService` dùng `ISaveStorage`; `EnemyBase`/`BossBase` dùng `IAIStrategy`.
5. **Liên kết (`-->` — Association):** `PlayerItemController` gọi hook công khai `BaseCharacter.SetStatSource(...)`; `AudioManager` quan sát `GameSettingsManager`.
6. **Phụ thuộc (`..>` — Dependency):** `BaseCharacter` gọi `DamageCalculator`; `BuffStackResolver` lắp `StatDecoratorBase`; `ShopRuleEngine` ném `InvalidPurchaseException` và dùng hằng `InventoryRuleEngine.MAX_STACK_PER_ITEM`; `MidMatchSaveService` ném `SaveCorruptedException`; `HighScoreService` gọi `HighScoreRanker`; `WorldEnemyFactory` tạo `EnemyBlueprint` cho `EnemyBase`.

```mermaid
classDiagram
    %% === 1. FROZEN CORE CONTRACTS (7 DIP INTERFACES) ===
    class IInputProvider {
        <<interface>>
        +float MoveX
        +bool JumpPressed
        +bool DropModifierHeld
    }
    class IStatSource {
        <<interface>>
        +float AttackDamageMultiplier
        +float MoveSpeedMultiplier
        +float MaxShieldCapacity
        +float DamageReflectAmount
        +float RagePerSecondBonus
    }
    class IItemEffect {
        <<interface>>
        +int ItemTypeId
        +string ItemName
        +CanApply(ItemUseContext) bool
        +ApplyEffect(ItemUseContext) ItemEffectResult
    }
    class IAIStrategy {
        <<interface>>
        +string StrategyId
        +ComputeAction(EnemyAIContext) AIActionDecision
    }
    class IEnemyFactory {
        <<interface>>
        +CreateBlueprint(string, int) EnemyBlueprint
    }
    class ISaveStorage {
        <<interface>>
        +Exists(string) bool
        +ReadAllText(string) string
        +WriteAllText(string, string) void
        +Delete(string) void
    }
    class IAudioService {
        <<interface>>
        +PlayBgm(string, float) void
        +PlaySfx(string, float) void
        +SetMasterVolume(float) void
    }

    %% === 2. DOMAIN EXCEPTION HIERARCHY ===
    class StickmanGameException {
        +string ErrorCode
    }
    class SaveCorruptedException {
        +string StorageKey
    }
    class InvalidGameConfigException {
        +string ConfigKey
    }
    class InvalidPurchaseException {
        +string ItemId
    }
    class InvalidCombatStateException {
        +string CurrentStateName
    }

    StickmanGameException <|-- SaveCorruptedException : Inheritance
    StickmanGameException <|-- InvalidGameConfigException : Inheritance
    StickmanGameException <|-- InvalidPurchaseException : Inheritance
    StickmanGameException <|-- InvalidCombatStateException : Inheritance

    %% === 3. TV1 COMBAT, AI & FACTORY SUBSYSTEM ===
    class BaseCharacter {
        <<abstract>>
        +SetStatSource(IStatSource) void
        +SetInputProvider(IInputProvider) void
        +ResetStatSource() void
    }
    class InputHandler
    class BaseStatSource
    class DamageCalculator
    class RageRuleEngine
    class EnemyBase {
        <<abstract>>
    }
    class BossBase {
        <<abstract>>
    }
    class MeleeChaseStrategy
    class WorldEnemyFactory

    IInputProvider <|.. InputHandler : Realization
    IStatSource <|.. BaseStatSource : Realization
    IAIStrategy <|.. MeleeChaseStrategy : Realization
    IEnemyFactory <|.. WorldEnemyFactory : Realization
    BaseCharacter o-- IInputProvider : Aggregation
    BaseCharacter o-- IStatSource : Aggregation
    BaseCharacter *-- RageRuleEngine : Composition
    BaseCharacter ..> DamageCalculator : Dependency
    BaseCharacter ..> InvalidCombatStateException : Dependency
    EnemyBase o-- IAIStrategy : Aggregation
    BossBase o-- IAIStrategy : Aggregation
    WorldEnemyFactory ..> EnemyBase : Dependency

    %% === 4. TV2 DECORATOR, ITEM STRATEGY, ECONOMY, PERSISTENCE & SETTINGS ===
    class StatDecoratorBase {
        <<abstract>>
        #IStatSource Inner
    }
    class SpinalFluidShieldDecorator
    class UltraDivineWaterDecorator
    class RageRegenDecorator
    class BuffStackResolver {
        +ApplyOrRefresh(...) void
        +Tick(float) void
        +UpdateShield(string, float) void
        +BuildStatChain(IStatSource) IStatSource
        +ExportSnapshots() List~BuffSnapshotDTO~
        +RestoreSnapshots(...) void
    }
    class SenzuBeanItemEffect
    class RageElixirItemEffect
    class ItemEffectRegistry {
        +Register(IItemEffect) void
        +Execute(int, ItemUseContext) ItemEffectResult
    }
    class PlayerItemController {
        +TryUseSlot(int) bool
        +RegisterCustomEffect(IItemEffect) void
    }
    class ShopRuleEngine {
        +ValidatePurchaseOrThrow(...) void
        +EvaluatePurchase(...) ShopPurchaseResult
    }
    class InventoryRuleEngine {
        +AddItem(int, int) int
        +TryConsumeSlot(int, bool) bool
    }
    class ShopManager
    class InventoryManager
    class MidMatchSaveService {
        +SaveState(GameStateDTO, string) void
        +LoadState(string) GameStateDTO
    }
    class HighScoreService {
        +RecordScore(HighScoreEntryDTO) List
        +LoadTopScores(int?) List
    }
    class HighScoreRanker {
        +RankTopK(IReadOnlyList, int, int?) List
    }
    class FileJsonSaveStorage
    class GameSettingsManager
    class AudioManager
    class FakeAudioService

    IStatSource <|.. StatDecoratorBase : Realization
    StatDecoratorBase o-- IStatSource : Aggregation (Wraps)
    StatDecoratorBase <|-- SpinalFluidShieldDecorator : Inheritance
    StatDecoratorBase <|-- UltraDivineWaterDecorator : Inheritance
    StatDecoratorBase <|-- RageRegenDecorator : Inheritance
    BuffStackResolver ..> StatDecoratorBase : Dependency

    IItemEffect <|.. SenzuBeanItemEffect : Realization
    IItemEffect <|.. RageElixirItemEffect : Realization
    ItemEffectRegistry o-- IItemEffect : Aggregation
    PlayerItemController *-- BuffStackResolver : Composition
    PlayerItemController *-- ItemEffectRegistry : Composition
    PlayerItemController --> BaseCharacter : Association (SetStatSource)

    ShopManager *-- ShopRuleEngine : Composition
    InventoryManager *-- InventoryRuleEngine : Composition
    ShopRuleEngine ..> InvalidPurchaseException : Dependency
    ShopRuleEngine ..> InventoryRuleEngine : Dependency

    ISaveStorage <|.. FileJsonSaveStorage : Realization
    MidMatchSaveService o-- ISaveStorage : Aggregation
    MidMatchSaveService ..> SaveCorruptedException : Dependency
    HighScoreService o-- ISaveStorage : Aggregation
    HighScoreService ..> HighScoreRanker : Dependency

    IAudioService <|.. FakeAudioService : Realization (Test Double)
    AudioManager --> GameSettingsManager : Association (Observes)
```

---

## 3. Bảng kiểm chứng 6 Quan hệ UML trong Master Class Diagram

| # | Quan hệ UML | Ký hiệu Mermaid | Ví dụ cụ thể trong mã nguồn dự án |
| :-: | :--- | :---: | :--- |
| **1** | **Kế thừa (Inheritance)** | `<\|--` | `SpinalFluidShieldDecorator`, `UltraDivineWaterDecorator`, `RageRegenDecorator` kế thừa `StatDecoratorBase`; 4 ngoại lệ miền kế thừa `StickmanGameException`. |
| **2** | **Hiện thực (Realization)** | `<\|..` | `StatDecoratorBase` và `BaseStatSource` hiện thực `IStatSource`; `SenzuBeanItemEffect` và `RageElixirItemEffect` hiện thực `IItemEffect`; `FileJsonSaveStorage` hiện thực `ISaveStorage`; `InputHandler` hiện thực `IInputProvider`. |
| **3** | **Hợp thành (Composition)** | `*--` | `PlayerItemController` khởi tạo và sở hữu trọn vòng đời `BuffStackResolver` và `ItemEffectRegistry`; `ShopManager` sở hữu `ShopRuleEngine`; `InventoryManager` sở hữu `InventoryRuleEngine`. |
| **4** | **Tụ hợp (Aggregation)** | `o--` | `BaseCharacter` nhận tiêm `IStatSource` và `IInputProvider` từ bên ngoài; `StatDecoratorBase` bọc `IStatSource Inner`; `MidMatchSaveService` nhận `ISaveStorage` qua constructor injection (có thể thay bằng `InMemorySaveStorage` khi test). |
| **5** | **Liên kết (Association)** | `-->` | `PlayerItemController` giữ tham chiếu tới `BaseCharacter` để gọi `SetStatSource(...)` / `ResetStatSource()`; `AudioManager` đăng ký lắng nghe `GameSettingsManager.OnAudioSettingsChanged`. |
| **6** | **Phụ thuộc (Dependency)** | `..>` | `MidMatchSaveService` ném `SaveCorruptedException`; `ShopRuleEngine` ném `InvalidPurchaseException` và đọc `InventoryRuleEngine.MAX_STACK_PER_ITEM`; `HighScoreService` gọi phương thức tĩnh `HighScoreRanker.RankTopK(...)`; `BaseCharacter` gọi `DamageCalculator`. |

---

## 4. Điểm ghép nối không xâm lấn giữa TV2 và TV1

- TV1 sở hữu độc quyền `BaseCharacter.cs` và phơi bày hợp đồng đóng băng `IStatSource` cùng 2 hook công khai `SetStatSource(IStatSource)` và `ResetStatSource()`.
- TV2 **không sửa một dòng nào trong `BaseCharacter.cs`**, mà xây dựng toàn bộ chuỗi GoF Decorator qua `BuffStackResolver.BuildStatChain(BaseStatSource.Default)` và tiêm vào `BaseCharacter.SetStatSource(...)` mỗi khi kích hoạt/hết hạn buff hoặc khôi phục trận đấu từ JSON.
- Để tránh xung đột giữa `AudioManager` (56 clip BGM/SFX & `GameSettingsManager.OnAudioSettingsChanged`) và tầng test thuần C#, hợp đồng `IAudioService` trong `Stickman.CorePure` được kiểm chứng độc lập bằng `FakeAudioService` trong `Assets/Tests/CoreUnit/TV2/TestDoubles/`.
