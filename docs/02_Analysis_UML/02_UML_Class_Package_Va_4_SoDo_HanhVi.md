# Hồ Sơ Thiết Kế: UML Class, Kiến Trúc 3 Tầng & 4 Sơ Đồ Hành Vi Động (Mục 4.1, 4.2, 4.3)

## 1. Sơ đồ Kiến trúc Phân tầng (3 Tầng tách vật lý bằng Assembly — Mục 4.3)

```mermaid
flowchart TB
    subgraph T1["Tầng 1: Presentation & Unity Adapters (Assembly-CSharp)"]
        UI["UI / HUD / Modals<br/>UIManager, PauseMenuUI, SettingsModalUI, HighScoreModalUI"]
        CTRL["Character & Enemy Controllers<br/>GokuController, ErenController, DiendController, MechaBossController"]
        VFX["VFX & Audio Adapters (Zero-GC Pool)<br/>TitanCombatVfx, DarkKivaFreezeVfx, KaiokenOutlineVfx, AudioManager"]
        PERS["Persistence & Config Adapters<br/>FileJsonSaveStorage, MidMatchSaveManager, GameConfigLoader"]
    end

    subgraph T2["Tầng 2: Pure Domain & Rule Engines (Stickman.CorePure — 0 using UnityEngine)"]
        IF["DIP Contracts (7 Interfaces)<br/>IInputProvider, IStatSource, IItemEffect, ISaveStorage, IAudioService, IEnemyAiStrategy, IGameClock"]
        RULES["Rule Engines & Services<br/>DamageCalculator, WaveCompositionCalculator, ShopRuleEngine, MidMatchSaveService, HighScoreRanker"]
        PAT["GoF Patterns<br/>ItemEffectRegistry, BuffStackResolver, StatModifierDecorator"]
        DTO["Immutable DTOs & Domain Exceptions<br/>GameStateDTO, GameBalanceConfigDTO, StickmanGameException (5 loại)"]
    end

    subgraph T3["Tầng 3: Data & Verification"]
        DATA["ScriptableObjects & JSON Config<br/>12 LevelDataSO, 4 ItemDataSO, StreamingAssets/Config/game_balance.json"]
        TEST["Automated Tests (295 Tests)<br/>CoreUnit (20 files) + EditMode/PlayMode E2E (21 files)"]
    end

    T1 -->|"Phụ thuộc 1 chiều qua Interface (DIP)"| T2
    T1 --> DATA
    TEST --> T2
    TEST --> T1
```

* **Kiểm toán `using` tự động:** Script `Tools/verify_project.py` kiểm tra toàn bộ **68 file** trong `Assets/CorePure/` xác nhận **`no_unity_violations = 0`** (0 lệnh `using UnityEngine`).
* **Đánh đổi kiến trúc (W):** Tách `Stickman.CorePure` làm tăng số lớp DTO/Adapter (~25% boilerplate chuyển đổi giữa `Vector2`/`DTO` và `UnityEngine`), nhưng đổi lại chạy được **183 EditMode/CoreUnit tests** hoàn toàn độc lập với Physics/Scene của Unity, dễ tiêm lỗi (Fault-Injection) trong 30 giây và ngăn TV1/TV2 dẫm chân nhau.

---

## 2. Sơ đồ Lớp UML Tổng Thể (≥ 20 Lớp cốt lõi & Đủ 6 Quan hệ UML — Mục 4.1)

> 6 quan hệ UML được thể hiện đầy đủ: **Kế thừa (`<|--`)**, **Hiện thực (`<|..`)**, **Hợp thành (`*--`)**, **Kết tập (`o--`)**, **Liên kết (`-->`)**, **Phụ thuộc (`..>`)**.

```mermaid
classDiagram
    %% 1. Interfaces (Realization)
    class IDamageable {
        <<interface>>
        +TakeDamage(DamageData)
        +IsDead bool
    }
    class IStatSource {
        <<interface>>
        +GetAttackMultiplier() float
        +GetDefenseReduction() float
    }
    class IItemEffect {
        <<interface>>
        +EffectId string
        +Apply(ItemEffectContext)
    }
    class ISaveStorage {
        <<interface>>
        +Save(key, json)
        +Load(key) string
    }
    class IAudioService {
        <<interface>>
        +PlaySfx(id, vol)
        +PlayBgm(id)
    }

    %% 2. Character Hierarchy (Inheritance + Realization)
    class BaseCharacter {
        <<abstract>>
        #stats CharacterStatsSO
        #currentState CharacterState
        #isTransformed bool
        +TakeDamage(DamageData)
        +ExecuteSkill1()*
        +ExecuteSkill2()*
        +ExecuteTransform()*
    }
    class GokuController {
        -isKaiokenActive bool
        +ExecuteSkill1()
        +ExecuteSkill2()
        +ExecuteSpecialCombo()
    }
    class ErenController {
        -rockProjectilePrefab GameObject
        +ExecuteSkill2()
        +ExecuteSpecialCombo()
    }
    class DiendController {
        -activeLordKivaInstance LordKivaAI
        +ExecuteTransform()
        +ExecuteSpecialCombo()
    }
    class LordKivaAI {
        +ExecuteDarkKivaWingFreeze(dur, dmg)
    }

    IDamageable <|.. BaseCharacter
    BaseCharacter <|-- GokuController
    BaseCharacter <|-- ErenController
    BaseCharacter <|-- DiendController
    DiendController o-- LordKivaAI : summons (Aggregation)

    %% 3. Enemy & Boss Hierarchy
    class EnemyBase {
        #currentHealth float
        +TakeDamage(DamageData)
        +Freeze(duration)
    }
    class BossBase {
        #isPhase2 bool
        +TriggerPhase2()
    }
    class MechaBossController {
        -leftArm BossPartHitbox
        -rightArm BossPartHitbox
        -chestCore BossPartHitbox
    }
    class BossPartHitbox {
        +Role BossPartRole
        +TakeDamage(DamageData)
    }

    IDamageable <|.. EnemyBase
    EnemyBase <|-- BossBase
    BossBase <|-- MechaBossController
    MechaBossController *-- BossPartHitbox : owns 3 parts (Composition)

    %% 4. Pure Core Rules, Decorators & OCP Registry
    class DamageCalculator {
        +Calculate(CombatDamageInput) CombatDamageResult
    }
    class DefaultStatSource
    class BuffStackResolver {
        +Resolve(baseSource, activeBuffs) IStatSource
    }
    class ItemEffectRegistry {
        +Register(IItemEffect)
        +Resolve(effectId) IItemEffect
    }
    class SenzuHealEffect
    class RageElixirEffect
    class MidMatchSaveService {
        -storage ISaveStorage
        +SaveState(GameStateDTO)
        +LoadState() GameStateDTO
    }
    class FileJsonSaveStorage
    class HighScoreRanker {
        +InsertAndTrimTop10(list, entry)
    }
    class WaveCompositionCalculator {
        +CalculateEnemyScaling(wave, cfg)
    }

    IStatSource <|.. DefaultStatSource
    IStatSource <|.. BuffStackResolver
    IItemEffect <|.. SenzuHealEffect
    IItemEffect <|.. RageElixirEffect
    ItemEffectRegistry o-- IItemEffect : registry
    ISaveStorage <|.. FileJsonSaveStorage
    MidMatchSaveService --> ISaveStorage : DIP Association
    BaseCharacter ..> DamageCalculator : Dependency
    BaseCharacter --> IStatSource : uses
    BaseCharacter ..> IAudioService : Dependency
```

---

## 3. Bốn Sơ Đồ Hành Vi Động (`≥ 4 Sơ đồ` — Mục 4.2)

### Sơ đồ 1 — State Diagram: Vòng đời trạng thái nhân vật (`CharacterState` trong `BaseCharacter.cs`)

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Move : Input A/D
    Move --> Idle : Release A/D
    Idle --> Jump : Input K
    Move --> Jump : Input K
    Jump --> Idle : Land on Ground
    Idle --> Dash : Input L (CD OK)
    Move --> Dash : Input L (CD OK)
    Dash --> Attack : Input J (Combo Dash+J)
    Dash --> Skill : Input I & Transformed & Rage=30 (Combo Dash+I)
    Dash --> Idle : Dash Duration End
    Idle --> Attack : Input J
    Idle --> Skill : Input U / I
    Idle --> Block : Hold S
    Block --> Idle : Release S
    Idle --> Transform : Input O (Rage >= 30)
    Attack --> Idle : Anim End
    Skill --> Idle : Routine End
    Transform --> Idle : Invulnerable End (isTransformed=true)
    Idle --> Hurt : TakeDamage (!SuperArmor)
    Move --> Hurt : TakeDamage (!SuperArmor)
    Hurt --> Idle : Stagger End
    Hurt --> Dead : HP <= 0
    Idle --> Dead : HP <= 0
    Dead --> [*]
```

### Sơ đồ 2 — State Diagram: Boss Đa Bộ Phận & Chuyển Phase (`MechaBossController` / `BossBase`)

```mermaid
stateDiagram-v2
    [*] --> Phase1_Armored : Spawn (LeftArm & RightArm Alive)
    state Phase1_Armored {
        [*] --> Patrol
        Patrol --> RocketPunch : Range <= Melee
        Patrol --> LaserSweep : Cooldown Ready
        RocketPunch --> Patrol : Attack End
        LaserSweep --> Patrol : Attack End
    }
    Phase1_Armored --> Phase2_CoreExposed : LeftArm.IsDead && RightArm.IsDead
    state Phase2_CoreExposed {
        [*] --> CoreVulnerable : ChestCore x2 Damage
        CoreVulnerable --> EMPStunned : Player triggers EMP Terminal
        EMPStunned --> CoreVulnerable : Stun End
        CoreVulnerable --> EnragedBarrage : HP <= 40%
        EnragedBarrage --> CoreVulnerable : Cooldown
    }
    Phase2_CoreExposed --> Destroyed : HP <= 0
    Destroyed --> [*] : Trigger Stage Clear
```

### Sơ đồ 3 — Sequence Diagram: Luồng Combat, Tính Sát Thương & Hiệu Ứng (TV1 ↔ CorePure)

```mermaid
sequenceDiagram
    actor Player
    participant Ctrl as GokuController / ErenController
    participant Calc as DamageCalculator (CorePure)
    participant Stats as BuffStackResolver (IStatSource)
    participant Enemy as EnemyBase (IDamageable)
    participant VFX as TitanCombatVfx / DamagePopupManager

    Player->>Ctrl: Nhấn J / U / I / Dash+I
    Ctrl->>Stats: GetAttackMultiplier()
    Stats-->>Ctrl: multiplier (VD: Kaioken x1.5 / UltraWater x1.3)
    Ctrl->>Calc: Calculate(CombatDamageInput)
    Calc-->>Ctrl: CombatDamageResult (finalDmg, isCrit, breaksArmor)
    Ctrl->>Enemy: TakeDamage(DamageData)
    Enemy->>Enemy: Trừ HP, kiểm tra SuperArmor & HP <= 0
    Enemy->>VFX: SpawnPopup(finalDmg) + SpawnImpactVfx()
    Enemy-->>Ctrl: NotifyAttackerHit() -> Cộng Rage (+2..+5)
```

### Sơ đồ 4 — Sequence Diagram: Lưu / Tải Giữa Trận (`MidMatchSave`) & Fault-Injection Fallback (TV2 ↔ CorePure)

```mermaid
sequenceDiagram
    actor Player
    participant Pause as PauseMenuUI
    participant Mgr as MidMatchSaveManager
    participant Svc as MidMatchSaveService (CorePure)
    participant Codec as GameStateJsonCodec
    participant Store as FileJsonSaveStorage (ISaveStorage)

    Player->>Pause: Bấm "Lưu trận" (Pause Utility Bar)
    Pause->>Mgr: SaveCurrentMatch()
    Mgr->>Svc: SaveState(GameStateDTO)
    Svc->>Codec: Serialize(dto)
    Codec-->>Svc: jsonString
    Svc->>Store: Save("midmatch_save.json", jsonString)
    Store-->>Pause: Lưu thành công (Toast UI)

    Player->>Pause: Bấm "Tải trận" (hoặc JSON bị làm hỏng khi Fault-Injection)
    Pause->>Mgr: LoadSavedMatch()
    Mgr->>Svc: LoadState()
    Svc->>Store: Load("midmatch_save.json")
    Store-->>Svc: rawJson
    Svc->>Codec: Deserialize(rawJson)
    alt JSON hợp lệ
        Codec-->>Svc: GameStateDTO
        Svc-->>Mgr: Khôi phục HP, Rage, Wave, Hero, Items
    else JSON lỗi / rỗng / sai schema
        Codec-->>Svc: throw SaveCorruptionException
        Mgr->>Pause: Hiện thông báo an toàn, không crash (Fallback)
    end
```
