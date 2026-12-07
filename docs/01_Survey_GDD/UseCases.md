# ĐẶC TẢ USE CASE HỆ THỐNG — MULTI-DIMENSIONS STICKMAN

> **Môn học:** MI4090 — Lập trình hướng đối tượng (OOP)  
> **Phụ trách tài liệu:** Thành viên 2 (TV2 — `chinhdinh2210`)  
> **Cơ sở đối chiếu:** Nhánh `main` (`40e4933`), Unity `6000.5.4f1`, C# 9.0  

---

## 1. Sơ đồ Use Case Tổng thể (Phân tách 2 Phân hệ TV1 & TV2)

Hệ thống gồm **1 Actor chính** (`Người chơi / Player`) và **2 Actor phụ (Hệ thống)** (`Lưu trữ cục bộ JSON / PlayerPrefs` và `Cấu hình ngoài build game_balance.json`), phục vụ **9 Use Case cốt lõi** được phân chia rõ ranh giới sở hữu giữa TV1 (Chiến đấu, AI, Boss, Màn chơi) và TV2 (Tài khoản, Cửa hàng, Vật phẩm/Buff, Lưu/Tải trận, Xếp hạng, Âm thanh/Cài đặt).

```mermaid
flowchart LR
    Player(["Người chơi"])
    Storage[("Lưu trữ cục bộ JSON & PlayerPrefs")]
    Config[("Cấu hình game_balance.json")]

    subgraph SYS["Hệ thống MULTI-DIMENSIONS STICKMAN"]
        subgraph SUB1["Phân hệ TV1 — Combat, AI & Level"]
            UC01["UC-01: Điều khiển & Combo chiến đấu"]
            UC02["UC-02: Tích Nộ & Biến hình"]
            UC03["UC-03: Chơi Campaign 3 World / 12 Stage & Đấu Boss"]
            UC04["UC-04: Sinh tồn Endless & Luyện tập Training"]
        end

        subgraph SUB2["Phân hệ TV2 — Auth, Economy, Items, Save & UI"]
            UC05["UC-05: Đăng ký / Đăng nhập tài khoản cục bộ"]
            UC06["UC-06: Mua & Trang bị vật phẩm Q/E tại Shop"]
            UC07["UC-07: Kích hoạt vật phẩm & Buff Decorator trong trận"]
            UC08["UC-08: Lưu / Tải trạng thái trận đấu JSON"]
            UC09["UC-09: Xem Bảng xếp hạng Top-10 & Cài đặt"]
        end
    end

    Player --> UC01
    Player --> UC02
    Player --> UC03
    Player --> UC04
    Player --> UC05
    Player --> UC06
    Player --> UC07
    Player --> UC08
    Player --> UC09

    UC07 -.->|"include: cập nhật IStatSource"| UC01
    UC02 -.->|"extend: tăng tốc tích Nộ"| UC07

    UC03 --> Config
    UC04 --> Config
    UC06 --> Config
    UC05 --> Storage
    UC06 --> Storage
    UC08 --> Storage
    UC09 --> Storage
```

---

## 2. Bảng tổng hợp 9 Use Case cốt lõi

| Mã UC | Tên Use Case | Phân hệ | Mục tiêu chính | Lớp lõi / Adapter đại diện |
| :--- | :--- | :---: | :--- | :--- |
| **UC-01** | Điều khiển & Combo chiến đấu | TV1 | Di chuyển, nhảy, lướt (`Dash`), đỡ đòn (`Block` giảm 80% sát thương), đánh thường `J` (combo 3 đòn), kỹ năng `U`/`I` với kẹp biên map và kiểm tra trạng thái. | `InputHandler : IInputProvider`, `BaseCharacter`, `DamageCalculator`, `CombatRuleGuard` |
| **UC-02** | Tích Nộ & Biến hình | TV1 | Tích thanh Nộ trong biên `[0, 30]` (3 mốc x10: `+1.5/hit`, `+2.0/kill`), thi triển kỹ năng tốn 10 Nộ và Biến hình / Tuyệt kỹ tốn 30 Nộ (Goku Kaioken/SSJ, Eren Titan, Diend Complete + triệu hồi Lord Kiva). | `RageManager`, `RageRuleEngine`, `GokuController`, `ErenController`, `DiendController` |
| **UC-03** | Chơi Campaign 3 World / 12 Stage & Đấu Boss | TV1 | Chiến đấu qua 3 Thế giới (AoT — World 1, Dragon Ball — World 2, Kamen Rider Diend — World 3), 4 màn/thế giới, tương tác 14 Hazard môi trường, hạ 3 Boss 2-Phase (`WarHammer`, `Broly`, `MechaColossus`), nhận thưởng Xu & mở khóa màn kế tiếp. | `LevelManager`, `StageManager`, `WorldEnemyFactory`, `IAIStrategy`, `BossBase`, `CampaignHazardSpawner` |
| **UC-04** | Sinh tồn Endless & Luyện tập Training | TV1 | **Endless:** Sống sót qua các wave vô hạn (`WaveCompositionCalculator`, Boss mỗi 5 wave, hồi +10 HP giữa wave, hệ số mở rộng HP/DMG từ `game_balance.json`). **Training:** Bất tử, tự hồi sinh (`RespawnPlayerFullState`), dùng vật phẩm miễn phí (`IsTrainingFreeUseMode`). | `EndlessModeManager`, `WaveCompositionCalculator`, `TrainingModeManager`, `ObjectPool<T>` |
| **UC-05** | Đăng ký / Đăng nhập tài khoản cục bộ | TV2 | Tạo tài khoản (username 3–20 ký tự, password >= 4 ký tự, băm SHA-256 kèm salt 16 byte), đăng nhập, đăng xuất và tự động cô lập tiến trình (Xu, kho đồ, màn đã mở) theo từng tài khoản. | `AccountManager`, `AuthUIController`, `UserAccountRecord`, `AccountSaveDatabase` |
| **UC-06** | Mua & Trang bị vật phẩm Q/E tại Shop | TV2 | Mua 4 loại vật phẩm tiêu hao (Đậu Thần 30 Xu, Dịch Tủy Titan 60 Xu, Nước Siêu Thần 50 Xu, Tinh Chất Cuồng Nộ 40 Xu) trong danh sách cuộn `ScrollRect`, tự động gán hoặc đổi trang bị vào 2 ô phím tắt `Q` (Slot 0) và `E` (Slot 1). | `ShopManager`, `ShopRuleEngine`, `InventoryManager`, `InventoryRuleEngine`, `MainMenuHighScoreAndShopBootstrap` |
| **UC-07** | Kích hoạt vật phẩm & Buff Decorator trong trận | TV2 | Nhấn `Q`/`E` để thi triển chiến lược `IItemEffect` qua `ItemEffectRegistry`, lắp chuỗi GoF Decorator vào `BaseCharacter.SetStatSource(...)` qua `BuffStackResolver`, chạy VFX 4 khung hình và đếm ngược hết hạn/vỡ giáp. | `PlayerItemController`, `ItemEffectRegistry`, `IItemEffect`, `BuffStackResolver`, `StatDecoratorBase`, `ItemVfxAnimator` |
| **UC-08** | Lưu / Tải trạng thái trận đấu JSON | TV2 | Từ Pause Menu (`Esc`), nhấn `[LƯU TRẬN]` để tuần tự hóa toàn bộ `GameStateDTO` ra JSON (`Saves/midmatch_<user>.json`) và `[TẢI TRẬN]` để khôi phục trọn vẹn xuyên phiên (màn, wave, vị trí, HP trực tiếp không gọi `TakeDamage`, Nộ, biến hình, quái/boss đang sống, Xu, kho đồ, buff). | `MidMatchSaveManager`, `MidMatchSaveService`, `GameStateJsonCodec`, `FileJsonSaveStorage`, `PauseMenuUI` |
| **UC-09** | Xem Bảng xếp hạng Top-10 & Cài đặt | TV2 | Xem bảng xếp hạng Top-10 lọc theo chế độ (`Tất cả` / `Chiến dịch` / `Vô tận`), khử trùng theo `(username, gameMode)`; tùy chỉnh âm lượng Master/BGM/SFX, tắt tiếng, độ phân giải, VSync/FPS, rung màn hình và gán lại 12 phím điều khiển chống trùng. | `HighScoreManager`, `HighScoreService`, `HighScoreRanker`, `HighScoreModalUI`, `GameSettingsManager`, `SettingsModalUI`, `AudioManager` |

---

## 3. Đặc tả chi tiết các Use Case trọng tâm (Phân hệ TV2)

### UC-05: Đăng ký / Đăng nhập tài khoản cục bộ
- **Actor:** Người chơi.
- **Tiền điều kiện:** Đang ở `MainMenu.unity`, màn hình xác thực (`AuthUIController`) sẵn sàng.
- **Luồng chính:**
  1. Người chơi chọn **Đăng ký** hoặc **Đăng nhập**, nhập `username`, `password` (và `confirmPassword` khi đăng ký).
  2. `AccountManager.TryRegister` / `TryLogin` kiểm tra ràng buộc định dạng (`3 <= username.Length <= 20`, `password.Length >= 4`), sinh salt ngẫu nhiên 16 byte và đối chiếu băm SHA-256.
  3. Hệ thống nạp `UserAccountRecord`, đồng bộ Xu (`CurrencyManager`), Kho & trang bị Q/E (`InventoryManager`), màn mở khóa vào `PlayerPrefs`, ghi nguyên tử (`tmp -> File.Replace`) xuống `stickman_accounts.json`.
  4. Giao diện mở khóa `Screen1_MainMenu` kèm tên người chơi đang hoạt động.
- **Luồng ngoại lệ:**
  - Nếu `stickman_accounts.json` bị hỏng cú pháp JSON: `ParseAccountDatabaseOrThrow` ném `SaveCorruptedException`; `LoadDatabaseFromDisk` bắt đúng ngoại lệ miền, ghi log cấu trúc `[AccountManager][SAVE_CORRUPTED]` và khởi tạo lại cache rỗng mà không crash (xác minh bởi test `T5_A06`).
  - Sai mật khẩu hoặc trùng tên đăng nhập: trả thông báo lỗi tiếng Việt rõ ràng trên UI.

### UC-06: Mua & Trang bị vật phẩm Q/E tại Shop
- **Actor:** Người chơi.
- **Tiền điều kiện:** Đang ở màn hình Cửa hàng (`ShopPanel` trong `MainMenu.unity`).
- **Luồng chính:**
  1. Hệ thống hiển thị số dư Xu, thanh tóm tắt ô `Q`/`E`, và danh sách cuộn dọc `ScrollRect` chứa đủ **4 hàng vật phẩm** (`SenzuBean`, `SpinalFluid`, `UltraDivineWater`, `RageElixir` — hàng thứ 4 được nạp runtime bởi `MainMenuHighScoreAndShopBootstrap`).
  2. Người chơi nhấn nút **Mua** trên một hàng vật phẩm.
  3. `ShopManager` ủy quyền `ShopRuleEngine.EvaluatePurchase(...)` kiểm tra BVA (`itemTypeId > 0`, `price >= 0`, `owned < 99`, `coins >= price`).
  4. Giao dịch hợp lệ: trừ Xu qua `CurrencyManager.TrySpendCoins`, cộng kho qua `InventoryManager.AddItem`, tự động gán vào ô trống/hết hàng bằng `InventoryRuleEngine.TryAutoEquipIfSlotAvailable`, phát `OnPurchaseResult` và cập nhật toàn bộ UI.
  5. Người chơi có thể nhấn nút trang bị **Ô Q** hoặc **Ô E** trên từng hàng để hoán đổi loadout bất kỳ lúc nào.
- **Luồng ngoại lệ:**
  - `coins < price`: trả kết quả thất bại kèm thông điệp chuẩn `"Không đủ Xu!"`, không trừ Xu, không tăng số lượng kho.
  - `owned >= 99`: chặn mua và báo `"Kho đã đạt tối đa (99)!"`.
  - Gọi tầng kiểm định chặt (`ValidatePurchaseOrThrow` / `SetEquippedItemOrThrow`) với đầu vào vi phạm bất biến: ném `InvalidPurchaseException`.

### UC-07: Kích hoạt vật phẩm & Buff Decorator trong trận
- **Actor:** Người chơi.
- **Tiền điều kiện:** Đang trong `Stickman_DemoScene.unity`, nhân vật còn sống (`!IsDead`), không ở trạng thái đỡ đòn (`!IsBlocking`), ô `Q` hoặc `E` có vật phẩm khả dụng (số lượng `> 0`, hoặc đang ở chế độ `Training`).
- **Luồng chính:**
  1. Người chơi nhấn phím `Q` hoặc `E` (theo ánh xạ hiện tại của `InputHandler`).
  2. `PlayerItemController.TryUseSlot(slotIndex)` đồng bộ chỉ số vật phẩm từ `ConsumableItemSO` vào chiến lược `IItemEffect`, dựng `ItemUseContext` và gọi `ItemEffectRegistry.Execute(itemTypeId, context)`.
  3. Nếu `ItemEffectResult.Applied == true`, `InventoryManager.TryConsumeSlot` trừ 1 đơn vị kho (giữ nguyên ở chế độ `Training`).
  4. Hệ thống áp dụng hiệu ứng tức thời (hồi máu, cộng Nộ tức thì, giải hiệu ứng xấu) và đăng ký buff thời lượng vào `BuffStackResolver.ApplyOrRefresh(...)`.
  5. `BuffStackResolver.BuildStatChain(BaseStatSource.Default)` lắp chuỗi GoF Decorator mới và tiêm vào `BaseCharacter.SetStatSource(...)` (tuân thủ quy tắc chống cộng dồn kép); kích hoạt VFX 4 khung hình qua `ItemVfxAnimator` và phát sự kiện `OnItemActivated`.
  6. Mỗi khung hình `Update()`, `BuffStackResolver.UpdateShield(...)` và `BuffStackResolver.Tick(Time.deltaTime)` gỡ bỏ các buff hết hạn hoặc vỡ giáp rồi tái dựng chuỗi chỉ số sạch.
- **Luồng ngoại lệ:**
  - Hết vật phẩm, nhân vật đã chết hoặc đang `Block`: từ chối sử dụng, phát `OnItemUseFailed`, giữ nguyên số lượng kho.

### UC-08: Lưu / Tải trạng thái trận đấu JSON
- **Actor:** Người chơi.
- **Tiền điều kiện:** Đang trong trận đấu (`Stickman_DemoScene.unity`), nhân vật còn sống (`Save`) hoặc đã có tệp `Saves/midmatch_<username>.json` (`Load`).
- **Luồng chính (Lưu trận):**
  1. Người chơi nhấn `Esc` mở `PauseMenuUI`; thanh `PauseUtilityBar` (căn giữa đối xứng `[-95, +95]`) hiển thị hai nút `[LƯU TRẬN]` và `[TẢI TRẬN]`.
  2. Nhấn `[LƯU TRẬN]` -> `MidMatchSaveManager.SaveCurrentMatch` thu thập đầy đủ `GameStateDTO` (thế giới, màn, wave hiện tại, tọa độ, HP/MaxHP, Nộ, trạng thái biến hình, khiên ảo, danh sách `activeEnemies` gồm cả quái thường và boss kèm phase/enraged, Xu, kho 4 vật phẩm, loadout Q/E, `activeBuffs`, điểm và thời gian).
  3. `MidMatchSaveService.SaveState` kiểm định bất biến qua `GameStateDTO.Validate`, đóng dấu `savedAtUtc` từ `IGameClock`, tuần tự hóa bằng `GameStateJsonCodec` và ghi tệp qua `ISaveStorage` (`FileJsonSaveStorage`).
- **Luồng chính (Tải trận):**
  1. Nhấn `[TẢI TRẬN]` -> `MidMatchSaveService.LoadState` đọc JSON, giải mã và kiểm định `Validate()`.
  2. `MidMatchSaveManager` đặt lại `PlayerPrefs` (chế độ, nhân vật, thế giới, màn), lưu `pendingRestoreState`, nạp lại `Stickman_DemoScene`.
  3. Sau khi scene tải xong, khôi phục Xu, kho đồ, đúng Wave (Campaign/Endless), danh sách quái/boss đang sống, tọa độ nhân vật, trạng thái biến hình, **khôi phục HP trực tiếp không gọi `TakeDamage`** (tránh kích hoạt hurt VFX và cộng Nộ giả `HitRageAmount`), Nộ và chuỗi buff Decorator.
- **Luồng ngoại lệ:**
  - Tệp JSON bị sửa sai cú pháp hoặc vi phạm bất biến (ví dụ `coins < 0`, `playerHp > playerMaxHp`, `schemaVersion <= 0`): `GameStateJsonCodec` / `GameStateDTO.Validate` ném `SaveCorruptedException`; `MidMatchSaveManager` bắt ngoại lệ, ghi log `[MidMatchSaveManager][SAVE_CORRUPTED]` và báo đỏ `"Tệp lưu trận bị hỏng hoặc sai định dạng!"` trên `PauseUtilityBar` mà không làm sập game.

### UC-09: Xem Bảng xếp hạng Top-10 & Cài đặt
- **Actor:** Người chơi.
- **Tiền điều kiện:** Ở `MainMenu.unity` (nút `[XẾP HẠNG]` do `MainMenuHighScoreAndShopBootstrap` gắn góc dưới-phải; nút `[CÀI ĐẶT]` ở MainMenu hoặc PauseMenu).
- **Luồng chính (HighScore):**
  1. Sau mỗi trận Campaign hoặc Endless kết thúc (`OnStageCompleted` / `OnStageFailed`), `HighScoreManager` tự tính điểm và gọi `HighScoreService.RecordScore(entry)`.
  2. `HighScoreRanker.RankTopK` lọc bản ghi lỗi, khử trùng theo `(username, gameMode)` không phân biệt hoa/thường (giữ kỷ lục cao nhất), sắp xếp theo `(score DESC, clearTimeSeconds ASC, worldOrWaveReached DESC, username ASC)` và cắt Top-10.
  3. Khi mở `HighScoreModalUI`, người chơi có thể chuyển tab lọc `Tất cả` / `Chiến dịch` / `Vô tận` theo thời gian thực.
- **Luồng chính (Cài đặt & Phím tắt):**
  1. Người chơi mở `SettingsModalUI` gồm các tab Âm thanh (Master/BGM/SFX + Mute + nút thử SFX), Hiển thị & Hiệu ứng (Fullscreen, độ phân giải 1080p/900p/720p, VSync, FPS 60/120/Unlimited, rung màn hình, popup sát thương, hit sparks) và Điều khiển (2 preset `DefaultWasd`, `ArrowKeysZx` + tùy chỉnh 12 phím `GameInputAction`).
  2. `KeyBindingMap.TrySetBinding` đảm bảo bất biến **0 phím trùng lặp** (chế độ `Reject` hoặc `Swap`), khóa phím `Escape` cho hành động `Pause`.
  3. `GameSettingsManager` lưu cấu hình và phát sự kiện `OnAudioSettingsChanged` / `OnKeyBindingsChanged` / `OnHudSettingsChanged` để `AudioManager`, `InputHandler` và HUD cập nhật ngay lập tức.
