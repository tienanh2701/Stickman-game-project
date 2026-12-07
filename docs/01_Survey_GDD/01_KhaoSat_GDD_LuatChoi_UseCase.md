# Hồ Sơ Phân Tích: Khảo Sát, GDD, Luật Chơi & Ánh Xạ Use Case ↔ Code (Mục 1.1 & 3.1)

## 1. Khảo sát game tham chiếu & Định vị sản phẩm (4W1H)

| Game tham chiếu | Nền tảng khảo sát | Điểm học hỏi | Điểm cải tiến trong *Multi-Dimensions Stickman* |
| :--- | :--- | :--- | :--- |
| **Stickman Fighter 5** | Web / Mobile | Nhịp đánh nhanh, phản hồi hit-stop rõ, dễ tiếp cận | Mở rộng từ đánh tại chỗ sang **Side-Scrolling Beat 'em Up** 12 màn (3 Worlds) + Endless + Training, tích hợp 3 nhân vật đa vũ trụ có biến hình. |
| **Dragon Ball Fierce Fighting / Z** | gamevui, game24h, Y8 | Hệ thống tụ nộ (Rage), biến hình Super Saiyan, Kamehameha, Genki Dama | Chuẩn hóa cơ chế nộ (0–30), tách luật tính sát thương & combo ra tầng thuần C# `Stickman.CorePure` để kiểm thử tự động 100%. |
| **Bleach vs Naruto / Naruto 2D** | gamevui, game24h, Y8 | Bộ kỹ năng đa dạng (`J/U/I/O`, `Dash+J`, `Dash+I`), đồng minh hỗ trợ | Xây dựng cơ chế **Lord Kiva AI** hỗ trợ 15s (Diend), **Attack Titan x2 scale + Rung Chấn** (Eren), và hệ thống **Shop + 4 vật phẩm tiêu hao (`Q/E`)**. |

* **What:** Game hành động đối kháng đi cảnh 2D (*Multi-Dimensions Stickman*) kết hợp 3 thế giới: *Attack on Titan* (World 1), *Dragon Ball* (World 2), *Kamen Rider Diend* (World 3).
* **Who:** Người chơi phổ thông yêu thích anime/stickman; phát triển bởi nhóm 2 thành viên (**TV1**: Core/Combat/AI/Spawner/Pool; **TV2**: Items/Economy/Save-JSON/Audio/UI/Art).
* **How:** Unity 6 (`6000.5.4f1`, C# .NET) với kiến trúc 3 tầng tách cứng `Stickman.CorePure` (68 file, 0 `using UnityEngine`).

---

## 2. Phân rã Luật chơi & Vòng lặp Game Loop ↔ Code

### 2.1. Vòng lặp Real-Time Game Loop
1. **Input Capture (`InputHandler` / `IInputProvider`):** Đọc phím di chuyển `A/D`, nhảy `K`, lướt `L`, đỡ `S`, đánh `J`, chiêu `U/I`, biến hình `O`, dùng vật phẩm `Q/E`, tạm dừng `Esc` (có chống xung đột phím trong `GameSettingsManager`).
2. **Pure Rule Evaluation (`Stickman.CorePure`):**
   * `DamageCalculator.Calculate(...)`: tính sát thương cuối theo chỉ số buff (`IStatSource` Decorator), tỉ lệ chí mạng, giảm sát thương (`DamageReduction`) và phá giáp (`SuperArmor`).
   * `CombatRuleEngine`: kiểm tra điều kiện chiêu thức, tiêu hao/tích lũy Nộ (`0..30`), cửa sổ combo (`Dash+J`, `Dash+I`).
   * `WaveCompositionCalculator.CalculateEnemyScaling(...)`: tính hệ số HP/DMG/Speed/Stagger theo wave và `game_balance.json`.
   * `ShopRuleEngine` & `InventoryRuleEngine`: kiểm tra đủ Xu, giới hạn tồn kho, gán slot `Q/E`, cooldown vật phẩm.
3. **Unity Adapter & Physics (`Assets/Scripts/`):** Thực thi di chuyển `Rigidbody2D`, quét `Hitbox`/`Projectile`, AI quái/Boss 2 Phase, Object Pooling VFX (`TitanCombatVfx`, `DarkKivaFreezeVfx`, `KaiokenOutlineVfx`, `HitSparkManager`, `DamagePopupManager`).
4. **Persistence & UI (`Assets/Scripts/Persistence/`, `UI/`):** Cập nhật HUD glassmorphism, lưu/tải giữa trận (`MidMatchSaveManager`), bảng xếp hạng Top-10 (`HighScoreManager`), tài khoản SHA-256 (`AccountManager`).

---

## 3. Bảng Ánh Xạ Use Case (10 UC ≥ 8 UC) ↔ Lớp Cài Đặt (Chia đều TV1–TV2)

| Mã UC | Tên Use Case | Phân hệ | Lớp Pure Logic (`CorePure/`) | Lớp Unity Adapter (`Assets/Scripts/`) |
| :--- | :--- | :---: | :--- | :--- |
| **UC-01** | Chiến đấu, Combo (`J`, `U`, `I`, `Dash+J`, `Dash+I`) | TV1 | `DamageCalculator`, `CombatRuleEngine`, `CombatDamageInput/Result` | `BaseCharacter`, `GokuController`, `ErenController`, `DiendController`, `Hitbox` |
| **UC-02** | Tích Nộ & Biến hình (`O`: SSJ / Attack Titan / Lord Kiva) | TV1 | `RageResourceRule`, `CharacterState` | `BaseCharacter.ExecuteTransform`, `LordKivaAI`, `KaiokenOutlineVfx`, `TitanCombatVfx` |
| **UC-03** | Chiến đấu 12 màn Campaign (3 Worlds) & Hazards | TV1 | `WaveCompositionCalculator`, `WorldType` | `StageManager`, `LevelManager`, `CampaignHazardSpawner`, `MapParallaxController` |
| **UC-04** | Chế độ Endless (Wave vô tận) & Training (Luyện tập) | TV1 | `WaveCompositionCalculator`, `GameBalanceConfigDTO` | `EndlessModeManager`, `TrainingModeManager` |
| **UC-05** | Đối đầu Quái thường, Elite & Boss 2 Phase / Đa bộ phận | TV1 | `IEnemyAiStrategy`, `BossPhaseRule` | `EnemyBase`, `BossBase`, `TetherBossController`, `BrolyBossController`, `MechaBossController` |
| **UC-06** | Đăng ký / Đăng nhập tài khoản (SHA-256) & Chơi ngay | TV2 | `AccountValidationRule`, `SimpleJsonCodec` | `AccountManager`, `AuthUI`, `UIManager` |
| **UC-07** | Mua, trang bị (`Q/E`) & sử dụng 4 Vật phẩm tiêu hao | TV2 | `ShopRuleEngine`, `InventoryRuleEngine`, `IItemEffect`, `ItemEffectRegistry`, `BuffStackResolver` | `ShopManager`, `InventoryManager`, `CurrencyManager`, `PlayerItemController`, `MainMenuHighScoreAndShopBootstrap` |
| **UC-08** | Lưu / Tải trận đấu đang chơi dở (`MidMatchSave`) | TV2 | `MidMatchSaveService`, `GameStateJsonCodec`, `GameStateDTO` | `MidMatchSaveManager`, `FileJsonSaveStorage`, `PauseMenuUI` |
| **UC-09** | Xem Bảng Xếp Hạng Top-10 (`HighScore`) | TV2 | `HighScoreRanker`, `HighScoreService` | `HighScoreManager`, `HighScoreModalUI` |
| **UC-10** | Cấu hình Âm thanh (56 clip `.ogg`), Rung màn hình & Phím | TV2 | `KeyBindingConflictRule`, `GameConfigService` | `AudioManager`, `GameSettingsManager`, `SettingsModalUI`, `CameraFollowBeatEmUp` |
