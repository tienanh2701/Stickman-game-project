# Hồ Sơ Kiểm Thử: Ma Trận Playtest Chéo, Bug Log 6 Cột & Kịch Bản Bảo Vệ (Mục 5.1, 5.2, 5.3)

## 1. Tổng Quan Bộ Kiểm Thử Tự Động (Kết quả thực chạy ngày 07/12/2026)

| Hạng mục kiểm chứng | Kết quả | Chi tiết |
| :--- | :---: | :--- |
| **`Tools/verify_project.py`** | **PASS 100%** | Roslyn `CorePure` (68 file), `Assembly-CSharp` (112 file), `Editor` (12 file) = **0 lỗi**; `CorePure` **0 `using UnityEngine`**; **486/486** sprite sạch; **0** thiếu `.meta`. |
| **Unity EditMode & CoreUnit Tests** | **183 / 183 PASS** | 20 file `CoreUnit` thuần C# (`TV1/` & `TV2/` dùng Test Doubles: `StubInputProvider`, `MockStatSource`, `SpyAudioService`, `FakeAudioService`, `InMemorySaveStorage`, `FakeClock`) + EditMode Integration Tests. |
| **Unity PlayMode E2E Tests** | **112 / 112 PASS** | Kiểm thử thực chạy Auth, PreMatch, Shop, Audio/Settings, Hitbox/Boss 2-Phase, Campaign/Endless/Training. |
| **Tổng Automated Tests** | **295 / 295 PASS** | `failed = 0`, `skipped = 0`, `exit = 0`. |

---

## 2. Ma Trận Playtest Chéo TV1 ↔ TV2 (18 Ca Kiểm Thử ≥ 15 Ca — Mục 5.2)

| Mã Ca | Phân hệ kiểm thử | Kịch bản thao tác thực tế | Kết quả kỳ vọng | Người test | Trạng thái |
| :---: | :--- | :--- | :--- | :---: | :---: |
| **PT-01** | Auth → MainMenu | Đăng ký tài khoản mới, thoát game mở lại và đăng nhập | Lưu `stickman_accounts.json` băm SHA-256, giữ nguyên Xu & vật phẩm | TV1 | PASS |
| **PT-02** | MainMenu → Shop | Mở Shop, cuộn xem đủ 4 vật phẩm (`SenzuBean`, `SpinalFluid`, `UltraDivineWater`, `RageElixir`), mua và gán phím `Q`/`E` | Trừ đúng Xu, icon hiển thị đầy đủ, nút gán `Q/E` hoạt động cho cả `RageElixir` | TV1 | PASS |
| **PT-03** | Settings & Keybinds | Đổi phím đánh/chiêu trùng nhau trong `SettingsModalUI`, chỉnh âm lượng BGM/SFX và thanh Rung màn hình | Chặn xung đột phím tức thì, âm lượng & cường độ rung thay đổi ngay | TV2 | PASS |
| **PT-04** | World 1 Campaign (S1–S4) | Chơi trọn 4 màn AoT (Pure/Beast/Female Titan → Boss WarHammer) | Map hiển thị nguyên vẹn không cắt nửa nhà, BGM đổi đúng màn Boss, qua màn thưởng Xu | TV2 | PASS |
| **PT-05** | World 2 Campaign (S1–S4) | Chơi trọn 4 màn Dragon Ball (Saibamen/Frieza/Nappa → Boss Broly 2 Phase) | Quái độc quyền đúng World 2, rung màn hình êm không chóng mặt | TV1 | PASS |
| **PT-06** | World 3 Campaign (S1–S4) | Chơi trọn 4 màn Diend (Shocker/Kasshin/ShadowMoon → Boss MechaColossus) | 2 tay & lõi ngực Boss Mecha gắn khít thân; phá 2 tay lộ lõi ngực nhận x2 sát thương | TV1 | PASS |
| **PT-07** | Goku Normal & Kaioken | Bấm `U` (Kaioken) khi chưa biến hình, đánh quái và chờ hết thời gian | Hiện viền đỏ ôm sát Goku khi bật Kaioken và **tắt sạch** khi hết hiệu lực | TV2 | PASS |
| **PT-08** | Goku SSJ & Genki Dama | Tích đủ 30 Nộ, bấm `O` biến hình SSJ, dùng `Dash+J` và `Dash+I` (Genki Dama) | Không còn vòng tròn vàng mờ; `Dash+J` không bị mây cam đè; Frame 5 ném cầu khớp đúng lúc phóng cầu (`t=0.62s`) | TV2 | PASS |
| **PT-09** | Eren Normal & Attack Titan | Hóa Attack Titan (`O`), thử đánh thường `J`, đập đất `U`, ném đá `I`, xoay kiếm `Dash+J` | Có sét vàng + hơi nước biến hình, hơi nước liên tục, đá 3.6x rơi theo quỹ đạo parabol chạm đất nổ chấn động anime | TV1 | PASS |
| **PT-10** | Eren Rumbling (`Dash+I`) | Ở dạng Titan đủ 30 Nộ bấm `Dash+I` | Xuất hiện 52 chân nền chân trời trong sương đỏ cam + 18–24 chân tiền cảnh giẫm ngẫu nhiên kèm nổ chấn động | TV2 | PASS |
| **PT-11** | Diend Normal vs Lord Kiva | Bấm `I` ở dạng Thường rồi triệu hồi Lord Kiva (`O`) và bấm `I` lần nữa | Chiêu `I` có cùng hiệu ứng `DiendPiercingCard` ở cả 2 dạng; Diend không hiện vòng tròn vàng mờ | TV1 | PASS |
| **PT-12** | Diend + Kiva Ultimate (`Dash+I`) | Khi Kiva đang có mặt & đủ 30 Nộ bấm `Dash+I` | Biểu tượng Kiva đỏ chuẩn thẻ bài lan rộng từ Kiva ra khắp map; quái hiện viền đỏ ôm dáng và bất động (bỏ băng xanh & sét) | TV2 | PASS |
| **PT-13** | Items & Buff Stacking (`Q/E`) | Dùng liên tiếp `SenzuBean`, `SpinalFluid`, `UltraDivineWater`, `RageElixir` giữa trận | Hồi máu, cộng dồn buff giáp/công (Decorator), nạp nộ + hiện đủ 4 frame VFX từng vật phẩm | TV1 | PASS |
| **PT-14** | MidMatch Save & Load | Tạm dừng giữa màn (`Esc`), bấm Lưu trận → thoát ra Menu → vào lại & bấm Tải trận | Khôi phục chính xác HP, Nộ, Wave, nhân vật và vật phẩm hiện có | TV1 | PASS |
| **PT-15** | Fault-Injection Save JSON | Cố ý sửa hỏng cú pháp file `midmatch_save.json` rồi bấm Tải trận | Bắt `SaveCorruptionException`, hiện thông báo an toàn, **0 crash / 0 freeze** | TV2 | PASS |
| **PT-16** | Endless Mode & HighScore | Chơi Endless qua ≥3 wave, để thua và kiểm tra `HighScoreModalUI` | Wave tăng độ khó theo `WaveCompositionCalculator`, lưu & xếp hạng đúng Top-10 | TV2 | PASS |
| **PT-17** | Training Mode | Vào chế độ Luyện tập, thử toàn bộ combo và nút nạp đầy nộ / hồi máu | Dummy nhận sát thương + hiện DamagePopup chính xác, không bị chết khóa scene | TV1 | PASS |
| **PT-18** | Hazards & Interactive Objects | Tương tác Rương Nộ (đóng→mở), Cột Đá, Thùng Thuốc Súng, EMP Terminal | Sprite rương chuyển đúng Đóng/Mở, EMP làm choáng Boss Mecha đúng thời gian | TV2 | PASS |

---

## 3. Bảng Bug Log 6 Cột (10 Lỗi Thực Tế Đã Phát Hiện & Khắc Phục — Mục 5.2)

| Bug ID | Mức độ | Mô tả lỗi & Cách tái hiện | Nguyên nhân gốc rễ (Root Cause) | Cách khắc phục & Commit | Trạng thái |
| :---: | :---: | :--- | :--- | :--- | :---: |
| **BUG-01** | High | Hàng vật phẩm thứ 4 (`ShopRow_RageElixir`) không trang bị được phím `Q/E` và thiếu VFX | Thiếu wire sự kiện nút `Q/E` trong `MainMenuHighScoreAndShopBootstrap.cs` và chưa gán 4 frame `VFX_RageElixir_0..3.png` | Nối đầy đủ nút `Q/E` và gán 4 sprite VFX vào `RageElixirSO.asset` (`813115a8`) | Đã sửa & Verify |
| **BUG-02** | High | `verify_project.py` báo FAIL sau khi TV2 vẽ lại ảnh nền menu 1920x1080 | `check_sprites()` ép mọi ảnh trong `Sprites/UI/` phải có góc `(0,0)` trong suốt, kể cả 2 ảnh nền full-screen | Thêm whitelist 2 ảnh nền `MainMenu_ThreeHeroes_Thumb.png` & `MenuGlobalBackground.png` trong `verify_project.py` (`9aea6a8a`) | Đã sửa & Verify |
| **BUG-03** | High | Nhà cửa trên map bị cắt dọc mất một nửa khi di chuyển | `MapParallaxController` lặp ngang `SpriteDrawMode.Tiled` lớp `Mid`/`Near` không liền mạch biên và `Parallax_Far` (`-48`) che kín `Map_W{w}_S{s}` (`-50`) | Hiển thị trực tiếp ảnh `Map_W{w}_S{s}.png` tỷ lệ đồng nhất với pan mượt `0.78x`, giữ `Ground`/`Mist`/`Particles` (`f0191815`) | Đã sửa & Verify |
| **BUG-04** | High | Boss Mecha World 3 bị tụt cả 2 cánh tay và lõi ngực xuống sát bàn chân | Commit căn chân `b72a5b5d` đổi pivot `Mecha_Body.png` về đáy `(0.5, 0)` nhưng `MechaBossController` vẫn dùng anchor cũ `y = 0.18` | Tính toán lại khớp vai theo pixel: Left `(-0.45, 1.15)`, Right `(-0.16, 1.22)`, ChestCore `(-0.33, 1.15)` scale `0.45` (`f0191815`) | Đã sửa & Verify |
| **BUG-05** | Medium | Chiêu `I` của Diend dạng Thường bắn tia thô, khác dạng Biến hình Kiva | Nhánh `isTransformed == false` trong `DiendController.PiercingCardShotRoutine` không gọi `ConfigureSkillVfx(DiendPiercingCard)` | Hợp nhất 2 nhánh dùng chung quy trình `ConfigureSkillVfx` và timing (`f0191815`) | Đã sửa & Verify |
| **BUG-06** | Medium | Viên đá chiêu `I` của Eren Titan bay ngang lơ lửng cao ngang đầu Titan | `ErenController` ném theo vector ngang `(facing, 0)` và `RockProjectile.prefab` có `gravityScale = 0` | Ném chéo nhẹ `(facing, -0.18)`, bật `gravityScale = 1.5f` cho `TitanBoulder`, tự nổ khi chạm `GROUND_Y + 0.35f` (`f0191815`) | Đã sửa & Verify |
| **BUG-07** | Medium | Genki Dama (`Dash+I` Goku SSJ) bị lệch pha hoạt ảnh nhân vật và lúc phóng cầu | `Goku_SpecialCombo.anim` kết thúc ở `0.50s` (Frame 5 lúc `0.42s`) trong khi `GenkiDamaRoutine` phóng cầu lúc `0.75s` | Đồng bộ keyframe `Goku_SpecialCombo.anim` (Frame 5 ở `0.62s`, tổng `0.90s`) khớp `0.18s` bay lên + `0.44s` gồng (`f0191815`) | Đã sửa & Verify |
| **BUG-08** | Medium | `Dash+J` Goku bị đám mây cam `FX_Explosion_0` đè lên nhân vật; Goku/Diend còn vòng vàng mờ | `KiExplosion.prefab` dùng `sortingOrder = 7 > 5` và sprite mây cam; `transformAuraEffect` vẫn bật | Hạ `sortingOrder = 4`, ẩn mây cam trên Goku `Dash+J`; tắt `transformAuraEffect` trên cả Goku & Diend (`f0191815`, `65f9a1e5`) | Đã sửa & Verify |
| **BUG-09** | Medium | Nhịp rung màn hình từ Boss/Hazard quá mạnh gây chóng mặt | `CameraFollowBeatEmUp.Shake` không có giảm chấn theo thời gian và không có trần biên độ | Thêm hệ số dịu `0.42x`, trần `0.18f`, trần thời lượng `0.38s` và giảm chấn bậc 2 (`f0191815`) | Đã sửa & Verify |
| **BUG-10** | Low | Cảnh báo biên dịch Roslyn `CS0169` biến `titanShockwavePrefab` chưa dùng sau khi nâng cấp `TitanCombatVfx` | Giữ field `[SerializeField]` cho tương thích prefab nhưng đã chuyển sang pool `TitanCombatVfx` | Bọc `#pragma warning disable/restore 0169` cho tương thích serialization prefab (`65f9a1e5`) | Đã sửa & Verify |

---

## 4. Kịch Bản Diễn Tập Live Fault-Injection & Debugger Watch — **[ĐÁNH DẤU: THUYẾT TRÌNH]**

> **Phần chuẩn bị trực tiếp cho buổi chấm vấn đáp (10–15 phút, mục 4.2 & 5.3):**

1. **Live Fault-Injection (30 giây — Mutation Check):**
   * *Phương án 1 (Combat biên):* Đổi `currentHp <= 0` thành `currentHp < 0` trong `DamageCalculator` → chạy `CoreUnit` Test Runner → test biên `HP == 0` lập tức chuyển **FAIL đỏ**.
   * *Phương án 2 (Persistence):* Chèn chuỗi JSON lỗi vào `InMemorySaveStorage` trong `Tv2PersistenceFaultInjectionTests` hoặc file `midmatch_save.json` thực tế → chứng minh bắt đúng `SaveCorruptionException`, game không crash.
2. **Live Debugger Breakpoint & Watch:**
   * Đặt Breakpoint tại `DamageCalculator.Calculate(...)` và `MidMatchSaveService.SaveState(...)` trong Visual Studio / Rider (Attach to Unity).
   * Cho giảng viên xem trực tiếp **Call Stack** (`GokuController → BaseCharacter → DamageCalculator`) và cửa sổ **Watch** (`CombatDamageInput`, `BuffStackResolver` multiplier, `CombatDamageResult`).
