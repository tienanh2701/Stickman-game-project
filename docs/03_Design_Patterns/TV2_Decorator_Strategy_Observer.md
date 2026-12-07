# PHÂN TÍCH MẪU THIẾT KẾ (GoF) & CÂY NGOẠI LỆ — PHÂN HỆ TV2

> **Môn học:** MI4090 — Lập trình hướng đối tượng (OOP)  
> **Phụ trách tài liệu:** Thành viên 2 (TV2 — `chinhdinh2210`)  
> **Phạm vi:** 3 GoF Design Patterns (**Decorator**, **Strategy**, **Observer**) + Cây ngoại lệ miền (`StickmanGameException`) + Bảng phân tích đánh đổi (**W — Trade-offs**)  
> **Cơ sở đối chiếu:** Mã nguồn thực tế nhánh `main` (`40e4933`)  

---

## 1. GoF Decorator Pattern — Hệ thống Buff Chỉ số Động (`IStatSource`)

### 1.1. Vấn đề cần giải quyết
Trong trận đấu, nhân vật có thể kích hoạt đồng thời nhiều vật phẩm tăng cường chỉ số khác nhau (`SpinalFluid`: +40 giáp ảo & +5 phản đòn; `UltraDivineWater`: x1.5 sát thương, x1.3 tốc độ & +2 Nộ/s; `RageElixir`: +3 Nộ/s; và các buff mới bổ sung sau này). Nếu dùng kế thừa tĩnh để biểu diễn mọi tổ hợp buff sẽ bùng nổ $2^k$ lớp con; còn nếu hard-code các biến cờ `bool hasBuffA, hasBuffB` trực tiếp trong `BaseCharacter.cs` sẽ vi phạm **OCP** và gây xung đột trực tiếp với phân hệ TV1.

### 1.2. Cấu trúc cài đặt thực tế
- **Component (`IStatSource`):** Giao diện đóng băng trong `Assets/CorePure/Interfaces/IStatSource.cs` gồm 5 thuộc tính chỉ đọc: `AttackDamageMultiplier`, `MoveSpeedMultiplier`, `MaxShieldCapacity`, `DamageReflectAmount`, `RagePerSecondBonus`.
- **ConcreteComponent (`BaseStatSource` / `DefaultStatSource`):** Cung cấp giá trị trung tính (`1f, 1f, 0f, 0f, 0f`) với cơ chế lọc `NaN` / `Infinity` / giá trị âm.
- **Abstract Decorator (`StatDecoratorBase`):** Nằm tại `Assets/CorePure/Patterns/Decorators/StatDecoratorBase.cs`, bọc `protected readonly IStatSource Inner` và cung cấp 5 thuộc tính `virtual` chuyển tiếp mặc định (nếu truyền `inner == null` sẽ tự fallback về `BaseStatSource.Default`).
- **Concrete Decorators (3 lớp thuần C#):**
  1. `SpinalFluidShieldDecorator`: cộng `MaxShieldCapacity` và `DamageReflectAmount`.
  2. `UltraDivineWaterDecorator`: nhân `AttackDamageMultiplier`, nhân `MoveSpeedMultiplier`, cộng `RagePerSecondBonus`.
  3. `RageRegenDecorator`: cộng `RagePerSecondBonus`.
- **Chain Coordinator (`BuffStackResolver`):** Giữ danh sách phẳng các buff đang chạy, chống nhân đôi khi tái sử dụng cùng `buffId`, đếm ngược thời lượng/giáp vỡ bằng `Tick(deltaTime)` và lắp lại chuỗi Decorator sạch qua `BuildStatChain(BaseStatSource.Default)`.

```mermaid
classDiagram
    class IStatSource {
        <<interface>>
        +float AttackDamageMultiplier
        +float MoveSpeedMultiplier
        +float MaxShieldCapacity
        +float DamageReflectAmount
        +float RagePerSecondBonus
    }
    class BaseStatSource
    class StatDecoratorBase {
        <<abstract>>
        #IStatSource Inner
    }
    class SpinalFluidShieldDecorator
    class UltraDivineWaterDecorator
    class RageRegenDecorator
    class BuffStackResolver

    IStatSource <|.. BaseStatSource
    IStatSource <|.. StatDecoratorBase
    StatDecoratorBase o-- IStatSource : wraps
    StatDecoratorBase <|-- SpinalFluidShieldDecorator
    StatDecoratorBase <|-- UltraDivineWaterDecorator
    StatDecoratorBase <|-- RageRegenDecorator
    BuffStackResolver ..> StatDecoratorBase : builds chain
```

### 1.3. Quy tắc Chống Cộng Dồn Kép (Anti-Double-Counting Contract)
`BaseCharacter` của TV1 vừa giữ hàm HUD/trạng thái cũ (`ActivateSpinalFluidBuff`, `ActivateUltraWaterBuff`) vừa đọc 5 chỉ số qua `IStatSource`. Để tuyệt đối không tính trùng hệ số 2 lần, `PlayerItemController` áp dụng giao ước rõ ràng:
- Mọi chỉ số chiến đấu (hệ số sát thương, tốc độ, phản đòn, tốc độ hồi Nộ) được tính **duy nhất 1 lần** từ chuỗi GoF Decorator tiêm qua `baseCharacter.SetStatSource(buffResolver.BuildStatChain(BaseStatSource.Default))`.
- Khi gọi `ActivateSpinalFluidBuff(duration, shield, 0f)` và `ActivateUltraWaterBuff(duration, 1f, 1f, 0f)`, TV2 truyền giá trị trung tính (`reflect = 0f`, `dmgMul = 1f`, `spdMul = 1f`, `ragePerSec = 0f`) để chỉ đồng bộ thanh khiên ảo và bộ đếm HUD mà không cộng dồn kép.

---

## 2. GoF Strategy Pattern — Chiến lược Hiệu ứng Vật phẩm (`IItemEffect` & `ItemEffectRegistry`)

### 2.1. Vấn đề cần giải quyết
Ở phiên bản cũ, `PlayerItemController` dùng câu lệnh `switch (itemType)` cứng để xử lý từng vật phẩm. Mỗi lần thêm vật phẩm mới (như vật phẩm thứ 4 `RageElixir` hoặc vật phẩm thứ 5 khi kiểm tra Live OCP) đều buộc phải sửa trực tiếp lớp điều phối trung tâm, vi phạm **OCP** và **SRP**.

### 2.2. Cấu trúc cài đặt thực tế (Điểm neo Live OCP của TV2)
- **Strategy Interface (`IItemEffect`):** Định nghĩa `ItemTypeId`, `ItemName`, `CanApply(ItemUseContext)` và `ApplyEffect(ItemUseContext) -> ItemEffectResult`.
- **4 Concrete Strategies (`Assets/CorePure/Patterns/Items/`):**
  1. `SenzuBeanItemEffect` (`id = 1`): hồi máu tức thì (`+10 HP`), từ chối khi đã đầy máu (`CurrentHp >= MaxHp`) hoặc đã chết.
  2. `SpinalFluidItemEffect` (`id = 2`): cấp giáp ảo (`+40 Shield`), phản đòn (`+5 Reflect`) trong `30s`.
  3. `UltraDivineWaterItemEffect` (`id = 3`): giải hiệu ứng xấu, cấp `x1.5 DMG`, `x1.3 SPD`, `+2 Rage/s` trong `60s`.
  4. `RageElixirItemEffect` (`id = 4`): cộng `+5 Rage` tức thì và `+3 Rage/s` trong `20s`.
- **Strategy Registry (`ItemEffectRegistry`):** Quản lý ánh xạ `Dictionary<int, IItemEffect>`, hỗ trợ `Register(IItemEffect)` và `Execute(int itemTypeId, ItemUseContext)`.
- **Khả năng mở rộng Live OCP:** Để thêm vật phẩm thứ 5 (ví dụ `TitanAegisItemEffect`), chỉ cần tạo 1 lớp mới hiện thực `IItemEffect` và gọi `registry.Register(new TitanAegisItemEffect())` — **0 dòng chỉnh sửa** trong `ItemEffectRegistry` hay `PlayerItemController` (được khóa tự động bằng test `ItemEffectRegistry_LiveOcpCustomEffect_RegistersAndExecutesWithoutModifyingRegistry`).

---

## 3. GoF Observer Pattern — Đồng bộ Sự kiện Kinh tế, Chiến đấu, Bảng xếp hạng & Âm thanh

### 3.1. Vấn đề cần giải quyết
Nhiều phân hệ hiển thị và tiện ích (`ShopManager`, `HudItemSlotsUI`, `CoinCounterUI`, `AccountManager`, `HighScoreManager`, `AudioManager`) cần phản ứng tức thì khi Xu, Kho đồ, Trận đấu hoặc Cài đặt thay đổi. Nếu các lớp nguồn giữ tham chiếu cứng tới tất cả lớp tiêu thụ sẽ tạo khớp nối chặt (tight coupling) và khó kiểm thử đơn vị.

### 3.2. Bản đồ Publisher -> Subscriber trong mã nguồn thực tế

| Publisher (Nguồn phát `event Action`) | Sự kiện | Subscribers (Lớp lắng nghe) | Cơ chế chống rò rỉ bộ nhớ |
| :--- | :--- | :--- | :--- |
| `CurrencyManager` | `OnCoinsChanged(int)` | `ShopManager`, `AccountManager`, `CoinCounterUI` | Gỡ `-=` đối xứng trong `OnDisable` / `OnDestroy`. |
| `InventoryManager` | `OnInventoryChanged` | `ShopManager`, `AccountManager`, `HudItemSlotsUI` | Gỡ `-=` đối xứng trong `OnDisable` / `OnDestroy`. |
| `ShopManager` | `OnPurchaseResult(type, ok, msg)` | Giao diện Shop & hệ thống phản hồi người chơi | Tách logic giao dịch (`ShopRuleEngine`) khỏi phản hồi UI. |
| `PlayerItemController` | `OnItemActivated(slot, type)`, `OnItemUseFailed(slot)` | `HudItemSlotsUI` & phản hồi kích hoạt vật phẩm | Đăng ký/gỡ `InputHandler.OnItemQEvent` / `OnItemEEvent` đối xứng. |
| `LevelManager` (TV1) | `OnStageCompleted`, `OnStageFailed` | `HighScoreManager` (tự ghi nhận điểm cuối trận) | Gỡ `-=` trong `UnsubscribeLevelManager()` & `OnDestroy`. |
| `GameSettingsManager` | `OnAudioSettingsChanged`, `OnKeyBindingsChanged`, `OnHudSettingsChanged` | `AudioManager` (`RefreshVolumes`), `InputHandler`, Battle HUD | Hủy đăng ký `-=` trong `OnDestroy` / `OnDisable`; kiểm định qua `T5_B02`. |

- **Lưu ý kiến trúc DIP cho Audio:** Giao diện đóng băng `IAudioService` trong `Stickman.CorePure/Interfaces/` được kiểm chứng độc lập bằng Test Double **`FakeAudioService`** (`Assets/Tests/CoreUnit/TV2/TestDoubles/FakeAudioService.cs`), trong khi ở runtime Unity `AudioManager` phát 56 clip BGM/SFX và phản ứng tức thời theo sự kiện `GameSettingsManager.OnAudioSettingsChanged`.

---

## 4. Cây Ngoại lệ Miền (`StickmanGameException`) & Khắc phục Lỗi Nuốt Ngoại lệ

### 4.1. Phân cấp 5 lớp Ngoại lệ trong `Assets/CorePure/Exceptions/`
- **`StickmanGameException`** *(lớp gốc, mang mã lỗi có cấu trúc `ErrorCode`)*:
  1. **`SaveCorruptedException`** (`ErrorCode = "SAVE_CORRUPTED"`, `StorageKey`): ném ra khi JSON lưu trận/tài khoản/bảng xếp hạng sai cú pháp, thiếu tệp hoặc vi phạm bất biến (`coins < 0`, `playerHp > playerMaxHp`, `schemaVersion <= 0`, thiếu `savedAtUtc`).
  2. **`InvalidGameConfigException`** (`ErrorCode = "INVALID_CONFIG"`, `ConfigKey`): ném ra khi `game_balance.json` bị hỏng hoặc tham số cân bằng vượt biên (`playerBaseMaxHp <= 0`, `blockDamageMultiplier ∉ [0, 1]`, `price < 0`, `enemyHpMultiplier <= 0`).
  3. **`InvalidPurchaseException`** (`ErrorCode = "INVALID_PURCHASE"`, `ItemId`): ném ra bởi `ShopRuleEngine.ValidatePurchaseOrThrow` và `InventoryRuleEngine.SetEquippedItemOrThrow` khi mua vật phẩm không hợp lệ, giá âm, hết Xu, kho chạm trần 99 hoặc gán sai chỉ số ô (`slot ∉ {0, 1}`).
  4. **`InvalidCombatStateException`** (`ErrorCode = "INVALID_COMBAT_STATE"`, `CurrentStateName`): ném ra bởi tầng chiến đấu khi hành động vi phạm trạng thái (`Dead`/`Stunned`).

### 4.2. Nguyên tắc Fail-Fast ở Domain Core & Graceful Recovery ở Unity Boundary
- Trong tầng lõi `Stickman.CorePure`: không bao giờ nuốt lỗi — phát hiện sai phạm là ném đúng ngoại lệ miền ngay lập tức.
- Tại tầng biên Unity (`AccountManager`, `MidMatchSaveManager`, `HighScoreManager`, `GameConfigLoader`, `GlassHudTheme`, `UIManager`, `MenuBackgroundLoader`): đã sửa triệt để toàn bộ **6 khối `catch` nuốt lỗi trống** (commit `b33fd99`), chỉ bắt đúng ngoại lệ cụ thể (`SaveCorruptedException`, `InvalidGameConfigException`, `IOException`, `UnauthorizedAccessException`, `ArgumentException`), ghi log có cấu trúc `[ClassName][ErrorCode]` bằng `Debug.Log` (tránh làm hỏng `ScopedLogCapture` của `T5_B02`/`T5_B10`) và phục hồi an toàn mà không làm sập ứng dụng.

---

## 5. Bảng Phân tích Đánh đổi Thiết kế (Trade-off Analysis — W)

| Mẫu / Cơ chế | Thành phần cốt lõi TV2 | Nguyên lý SOLID | Ưu điểm đạt được | Nhược điểm, Biện pháp giảm thiểu & **Khi nào KHÔNG nên dùng (W)** |
| :--- | :--- | :--- | :--- | :--- |
| **GoF Decorator** | `IStatSource`, `StatDecoratorBase`, 3 Concrete Decorators, `BuffStackResolver` | **OCP**, **SRP**, **LSP**, **DIP** | Cộng dồn động mọi tổ hợp buff mà không bùng nổ $2^k$ lớp con; không chạm vào `BaseCharacter.cs` của TV1; cô lập kiểm thử từng buff thuần C#. | **Nhược:** Khó tháo 1 mắt xích ở giữa chuỗi bọc; chuỗi dài tăng số lần gọi ảo.<br/>**Giảm thiểu:** `BuffStackResolver` giữ danh sách phẳng và tái dựng chuỗi sạch $O(n)$ chỉ khi danh sách buff đổi.<br/>**KHÔNG dùng khi:** Hệ số chỉ cần 1 phép cộng tổng tuyến tính cố định vĩnh viễn không có logic riêng (lúc đó một `struct` cộng tổng đơn giản hơn). |
| **GoF Strategy** | `IItemEffect`, 4 lớp `*ItemEffect`, `ItemEffectRegistry` | **OCP**, **SRP**, **DIP** | Xóa bỏ hoàn toàn `switch(itemType)` trong `PlayerItemController`; thêm vật phẩm mới không sửa mã cũ (Live OCP). | **Nhược:** Tăng số lượng file/lớp nhỏ; cần lớp đăng ký `ItemEffectRegistry` để quản lý ánh xạ `itemTypeId`.<br/>**KHÔNG dùng khi:** Tập hành vi chỉ có 1–2 nhánh tĩnh nhỏ và chắc chắn không mở rộng trong tương lai. |
| **GoF Observer** | `event Action` trên `CurrencyManager`, `InventoryManager`, `ShopManager`, `LevelManager`, `GameSettingsManager` -> `AudioManager`, `HighScoreManager`, UI | **OCP**, **DIP**, **ISP** | Giảm khớp nối giữa logic miền và UI/Âm thanh/Xếp hạng; dễ thay bằng Test Double (`FakeAudioService`). | **Nhược:** Quên hủy đăng ký `-=` gây rò rỉ bộ nhớ và `MissingReferenceException` khi chuyển Scene; khó kiểm soát thứ tự gọi khi nhiều subscriber phụ thuộc nhau.<br/>**Giảm thiểu:** Luôn cặp đôi `+=` / `-=` trong `OnEnable`/`OnDisable`/`OnDestroy` và kiểm tra bằng `T5_B02`.<br/>**KHÔNG dùng khi:** Bên gọi cần giá trị trả về trực tiếp hoặc bắt buộc thứ tự thực thi đồng bộ chặt chẽ. |
| **Custom Domain Exceptions** | `StickmanGameException` & 4 lớp con | **SRP**, Fail-Fast & Boundary Isolation | Phân tách rạch ròi lỗi dữ liệu miền với lỗi hệ thống; mang ngữ cảnh rõ (`ErrorCode`, `StorageKey`, `ConfigKey`, `ItemId`) trên Debugger Call Stack; hỗ trợ kiểm thử Fault-Injection. | **Nhược:** Phát sinh chi phí tạo stack trace và rác bộ nhớ GC nếu bị lạm dụng trong vòng lặp thời gian thực.<br/>**Giảm thiểu:** Chỉ `throw` ở các thao tác rời rạc (Save/Load JSON, đọc Config, xác nhận giao dịch), tuyệt đối KHÔNG `throw` trong `Update()` 60 FPS; dùng luồng trả về `ShopPurchaseResult` / `ItemEffectResult` cho thao tác thường xuyên. |
