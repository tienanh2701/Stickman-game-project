# Hồ Sơ Design Patterns, Đánh Đổi (W) & Kịch Bản Live OCP (Mục 4.6)

## 1. Bảng Tổng Hợp 6 GoF Design Patterns trên Đủ 3 Nhóm (Cầu nối TV1 ↔ TV2)

| # | Nhóm GoF | Mẫu Thiết Kế | Vai trò & Lớp cài đặt thực tế trong Code | Cầu nối TV1 ↔ TV2 |
| :-: | :--- | :--- | :--- | :--- |
| 1 | **Creational** | **Factory / Registry** | `ItemEffectRegistry` (`CorePure/Patterns/ItemEffectRegistry.cs`), `EnemyFactory` / `CampaignHazardSpawner` | TV2 đăng ký `IItemEffect` mới; TV1 gọi thực thi mà không biết lớp cụ thể. |
| 2 | **Creational** | **Object Pool** | `CombatObjectPool`, `TitanCombatVfx` (256 slot), `DamagePopupManager` (36 slot), `HitSparkManager` | Tái sử dụng Projectile/VFX/Popup đạt **0 GC alloc/frame** khi giao tranh đông. |
| 3 | **Structural** | **Decorator** | `IStatSource`, `DefaultStatSource`, `BuffStackResolver`, `AttackBuffDecorator`, `DefenseBuffDecorator` (`CorePure/Patterns/Decorators/`) | Vật phẩm của TV2 (`SpinalFluid`, `UltraDivineWater`) cộng dồn buff lên chỉ số chiến đấu của TV1 mà không sửa `BaseCharacter`. |
| 4 | **Structural** | **Adapter** | `FileJsonSaveStorage` (`ISaveStorage`), `UnityGameClock` (`IGameClock`), `UnityInputProvider` (`IInputProvider`), `AudioManager` (`IAudioService`) | Cô lập hoàn toàn Unity API khỏi `Stickman.CorePure`; cho phép thay bằng `InMemorySaveStorage`, `FakeClock`, `SpyAudioService` khi test. |
| 5 | **Behavioral** | **Strategy** | `IItemEffect` (`SenzuHealEffect`, `SpinalArmorEffect`, `UltraWaterPowerEffect`, `RageElixirEffect`), `IEnemyAiStrategy` | Mở rộng chiêu/vật phẩm/AI theo nguyên lý **OCP** không cần thêm `if/switch`. |
| 6 | **Behavioral** | **State & Observer** | `CharacterState` / `EnemyState` FSM + C# `event Action<...>` (`OnHealthChanged`, `OnRageChanged`, `OnPartDestroyed`, `OnSettingsChanged`) | Tách rời logic chiến đấu (TV1) khỏi HUD/Audio/UI (TV2). |

---

## 2. Phân Tích Đánh Đổi Thiết Kế (Trade-off — Tiêu chí W)

1. **Decorator (`IStatSource`) vs Biến `float bonusDmg` trực tiếp trong `BaseCharacter`:**
   * *Chi phí:* Tăng thêm 5 lớp nhỏ (`IStatSource`, `DefaultStatSource`, `BuffStackResolver`, các Decorator) và cần kiểm tra `NaN/Infinity` guard khi cộng dồn.
   * *Lợi ích thực tế trong dự án:* TV2 thêm vật phẩm buff mới không phải chạm vào `BaseCharacter.cs` của TV1; dễ viết Unit Test kiểm tra biên cộng dồn (`Tv2DecoratorBoundaryTests`).
2. **Strategy + Registry (`IItemEffect` + `ItemEffectRegistry`) vs `switch (itemType)`:**
   * *Chi phí:* Cần bước đăng ký effect lúc khởi tạo và giữ khóa `EffectId` đồng bộ với `ItemDataSO`.
   * *Lợi ích:* Đạt **Open/Closed Principle (OCP)** tuyệt đối — thêm Item #4 (`RageElixir`) chỉ thêm 1 lớp `RageElixirEffect` + 1 `RageElixirSO`, **0 dòng sửa** trong `PlayerItemController`.
3. **Object Pool (`TitanCombatVfx` 256 slot) vs `Instantiate`/`Destroy`:**
   * *Chi phí:* Tốn bộ nhớ cố định ban đầu cho 256 `SpriteRenderer` ẩn và phải có `ResetStatics()` khi tắt Domain Reload.
   * *Lợi ích:* Khi Eren tung Rung Chấn (52 chân nền + 24 chân tiền cảnh + nổ chấn động), FPS vẫn giữ ổn định không bị khựng GC Spike.

---

## 3. Kịch Bản Diễn Tập Live OCP — **[ĐÁNH DẤU: THUYẾT TRÌNH]**

> **Mục tiêu bảo vệ (2–3 phút):** Chứng minh trước giảng viên có thể thêm 1 hiệu ứng vật phẩm mới (VD: `SpeedBoostEffect` tăng tốc độ chạy 20%) mà **sửa 0 dòng** trong lớp gọi `PlayerItemController` / `InventoryRuleEngine`.

1. Tạo 1 lớp mới `SpeedBoostEffect : IItemEffect` trong `Assets/CorePure/Patterns/ItemEffects/`.
2. Đăng ký vào `ItemEffectRegistry.Register(new SpeedBoostEffect())` tại điểm lắp ráp.
3. Chạy test mới trong `Tv2EconomyAndOcpTests.cs` xác nhận `registry.Resolve("speed_boost")` thực thi đúng mà không đụng tới bất kỳ `if/switch` nào ở lớp tiêu thụ.
