# MA TRẬN TRUY VẾT KIỂM THỬ ĐƠN VỊ — PHÂN HỆ TV2 (TEST MATRIX)

> **Môn học:** MI4090 — Lập trình hướng đối tượng (OOP)  
> **Phụ trách tài liệu:** Thành viên 2 (TV2 — `chinhdinh2210`)  
> **Thư mục mã kiểm thử:** `Assets/Tests/CoreUnit/TV2/` (`Stickman.Tests.CoreUnit.asmdef`)  
> **Cơ sở đối chiếu:** Nhánh `main` (`40e4933`)  

---

## 1. Tổng quan Bộ Kiểm thử Thuần Logic TV2

- **Tổng số ca kiểm thử trong `Assets/Tests/CoreUnit/TV2/`:** **64 `[Test]`** phân bố trên **7 file test** (gồm **50 test** thuộc các nhóm Decorator, Item Strategy, Economy BVA, Persistence, Fault-Injection, FakeAudio của TV2 + **14 test** cho `SettingsDataDTO` & `KeyBindingMap` đặt cùng thư mục TV2).
- **Tổng số Test Doubles:** **3 lớp** trong `Assets/Tests/CoreUnit/TV2/TestDoubles/`.
- **Độc lập hoàn toàn với Unity Engine:** **0 dòng `using UnityEngine;` / `using UnityEditor;`** trên toàn bộ `Assets/CorePure/` và `Assets/Tests/CoreUnit/` (đã kiểm chứng tự động bằng Gate).
- **Cấu trúc chuẩn:** 100% viết theo mẫu **AAA** (*Arrange – Act – Assert*), biên dịch sạch C# 9.0 (`0 error / 0 warning` với `-warnaserror+`), chạy nhanh `< 1 giây` trong Unity EditMode Test Runner.

### Tổng hợp số lượng theo từng tệp kiểm thử

| # | Tệp kiểm thử (`Assets/Tests/CoreUnit/TV2/`) | Số `[Test]` | Nhóm chức năng & Kỹ thuật kiểm thử chính |
| :-: | :--- | :---: | :--- |
| 1 | `Tv2DecoratorTests.cs` | 12 | GoF Decorator (`BaseStatSource`, 3 Concrete Decorators, `BuffStackResolver` cơ bản & snapshot) |
| 2 | `Tv2DecoratorBoundaryTests.cs` | 7 | Ca biên Decorator/Resolver (`NaN`/`Infinity`, case-insensitive, vỡ giáp, OCP custom decorator) + `FakeAudioService` |
| 3 | `Tv2ItemAndEconomyTests.cs` | 10 | Strategy `IItemEffect` (4 item + Live OCP), `InventoryRuleEngine`, `ShopRuleEngine` BVA |
| 4 | `Tv2EconomyAndOcpTests.cs` | 7 | Guard `ItemEffectRegistry`, Auto-Equip priority, Training Free-Use, `InvalidPurchaseException` BVA đầy đủ |
| 5 | `PersistenceAndConfigTests.cs` | 7 | `MidMatchSaveService` round-trip, `GameConfigService`, `HighScoreRanker`, `HighScoreService` |
| 6 | `Tv2PersistenceFaultInjectionTests.cs` | 7 | Fault-Injection `SaveCorruptedException` & `InvalidGameConfigException`, `ActiveEnemies` round-trip, `HighScoreRanker` tie-breaker đầy đủ |
| 7 | `SettingsAndKeyBindingTests.cs` | 14 | `KeyBindingMap` 12 phím chống trùng (`Reject`/`Swap`, khóa `Escape`, tự sửa CSV) & `SettingsDataDTO` |
| | **Tổng cộng (`Assets/Tests/CoreUnit/TV2/`)** | **64** | **50 TV2 Core Tests + 14 Settings/KeyBinding Tests** |

---

## 2. Danh mục 3 Test Doubles (`Assets/Tests/CoreUnit/TV2/TestDoubles/`)

| Test Double | Giao diện hiện thực | Vai trò trong kiểm thử thuần C# |
| :--- | :--- | :--- |
| **`FakeClock`** | `IGameClock` | Đóng băng và tiến thời gian xác định (`UtcNowIso`) để kiểm chứng dấu thời gian `savedAtUtc` / `achievedAtUtc` không phụ thuộc đồng hồ hệ thống. |
| **`InMemorySaveStorage`** | `ISaveStorage` | Mô phỏng ổ cứng bằng `Dictionary<string, string>` trong RAM; cho phép tiêm trực tiếp chuỗi JSON hỏng (Fault-Injection) mà không chạm tệp thật. |
| **`FakeAudioService`** | `IAudioService` | Ghi nhận (Spy) các lượt gọi `PlayBgm`/`PlaySfx` và kiểm định kẹp biên âm lượng `[0, 1]` mà không cần `AudioSource` của Unity. |

---

## 3. Ma trận Truy vết Chi tiết 64 Ca kiểm thử ↔ Use Case / Yêu cầu / Ca biên

### Nhóm A — GoF Decorator, `BuffStackResolver` & `FakeAudioService` (19 Tests)

| Mã | Tệp | Tên phương thức kiểm thử | UC / Luật kiểm chứng | Loại ca kiểm thử |
| :--- | :--- | :--- | :--- | :--- |
| `UT-D01` | `Tv2DecoratorTests` | `BaseStatSource_DefaultInstance_HasNeutralMultipliersAndZeroBonuses` | UC-07 / `IStatSource` | Chuẩn (`1, 1, 0, 0, 0`) |
| `UT-D02` | `Tv2DecoratorTests` | `SpinalFluidShieldDecorator_ValidValues_AddsShieldAndReflect` | UC-07 / Decorator #1 | Bình thường |
| `UT-D03` | `Tv2DecoratorTests` | `SpinalFluidShieldDecorator_NegativeOrNaNOrInfinity_ClampsToZero` | UC-07 / Bất biến `>= 0` | Ca biên (`NaN`/`Inf`/`<0`) |
| `UT-D04` | `Tv2DecoratorTests` | `UltraDivineWaterDecorator_ValidValues_ScalesMultipliersAndAddsRage` | UC-07 / Decorator #2 | Bình thường |
| `UT-D05` | `Tv2DecoratorTests` | `UltraDivineWaterDecorator_NegativeOrNaN_FallsBackToNeutralMultiplier` | UC-07 / Bất biến `> 0` | Ca biên (`NaN`/`<=0`) |
| `UT-D06` | `Tv2DecoratorTests` | `RageRegenDecorator_ValidAndEdgeValues_AddsRageSafely` | UC-07 / Decorator #3 | Bình thường + Ca biên |
| `UT-D07` | `Tv2DecoratorTests` | `BuffStackResolver_ApplyAndBuildStatChain_StacksDecoratorsCorrectly` | UC-07 / Cộng dồn chuỗi | Tổ hợp đa Decorator |
| `UT-D08` | `Tv2DecoratorTests` | `BuffStackResolver_Tick_ExpiresBuffWhenTimeElapses` | UC-07 / Hết hạn thời gian | Chuyển trạng thái |
| `UT-D09` | `Tv2DecoratorTests` | `BuffStackResolver_DepleteShield_ExpiresShieldDependentBuff` | UC-07 / Vỡ khiên ảo | Hết hạn theo khiên |
| `UT-D10` | `Tv2DecoratorTests` | `BuffStackResolver_ReapplySameBuff_RefreshesDurationWithoutDoubling` | UC-07 / Chống nhân đôi | Ca biên (Refresh) |
| `UT-D11` | `Tv2DecoratorTests` | `BuffStackResolver_NaNDeltaTimeOrDuration_DoesNotCorruptResolverState` | UC-07 / An toàn số học | Fault-Injection (`NaN`) |
| `UT-D12` | `Tv2DecoratorTests` | `BuffStackResolver_ExportAndRestoreSnapshots_PreservesActiveBuffState` | UC-08 / Save/Load Buff | Round-Trip Snapshot |
| `UT-D13` | `Tv2DecoratorBoundaryTests` | `FakeAudioService_TracksPlayback_AndClampsVolumeBoundaries` | UC-09 / DIP `IAudioService` | Test Double + BVA `[0,1]` |
| `UT-D14` | `Tv2DecoratorBoundaryTests` | `BuffStackResolver_ApplyOrRefresh_CaseInsensitive_RefreshesWithoutDuplicating` | UC-07 / Chuẩn hóa `buffId` | Ca biên hoa/thường |
| `UT-D15` | `Tv2DecoratorBoundaryTests` | `BuffStackResolver_IgnoresInvalidDurations_AndZeroShieldDependentBuff` | UC-07 / Chặn buff không hợp lệ | Ca biên `<= 0` / khiên `0` |
| `UT-D16` | `Tv2DecoratorBoundaryTests` | `BuffStackResolver_UpdateShieldZero_ExpiresOnlyShieldDependentBuff` | UC-07 / Cô lập buff độc lập | Ca biên đa buff |
| `UT-D17` | `Tv2DecoratorBoundaryTests` | `BuffStackResolver_TickIgnoresInvalidDeltaTime_AndRemovesExpiredInOnePass` | UC-07 / Duyệt ngược $O(n)$ | Ca biên nhiều buff hết hạn |
| `UT-D18` | `Tv2DecoratorBoundaryTests` | `BuffStackResolver_RestoreSnapshots_FiltersInvalidEntries_AndPreservesValidChain` | UC-08 / Lọc snapshot lỗi | Fault-Injection Snapshot |
| `UT-D19` | `Tv2DecoratorBoundaryTests` | `StatDecoratorBase_OpenClosed_AllowsStackingNewCustomDecoratorWithoutModifyingExistingClasses` | Live OCP Decorator | Xác minh OCP |

### Nhóm B — Strategy `IItemEffect`, Kho vật phẩm & Cửa hàng BVA (17 Tests)

| Mã | Tệp | Tên phương thức kiểm thử | UC / Luật kiểm chứng | Loại ca kiểm thử |
| :--- | :--- | :--- | :--- | :--- |
| `UT-E01` | `Tv2ItemAndEconomyTests` | `ItemEffectRegistry_DefaultRegistry_ExecutesAllFourItems` | UC-07 / 4 Chiến lược Item | Bình thường (4/4 item) |
| `UT-E02` | `Tv2ItemAndEconomyTests` | `ItemEffectRegistry_WhenPlayerDeadOrZeroQty_ReturnsRejected` | UC-07 / Tiền điều kiện | Từ chối an toàn |
| `UT-E03` | `Tv2ItemAndEconomyTests` | `ItemEffectRegistry_LiveOcpCustomEffect_RegistersAndExecutesWithoutModifyingRegistry` | Live OCP Strategy | Xác minh OCP |
| `UT-E04` | `Tv2ItemAndEconomyTests` | `ItemEffects_NaNOrNegativeParams_FallbackSafely` | UC-07 / An toàn tham số | Ca biên (`NaN`/`<0`) |
| `UT-E05` | `Tv2ItemAndEconomyTests` | `InventoryRuleEngine_AddItem_ClampsAtMaxStack99` | UC-06 / Bất biến `<= 99` | BVA biên trần 99 |
| `UT-E06` | `Tv2ItemAndEconomyTests` | `InventoryRuleEngine_ConsumeSlot_NormalVsFreeTrainingMode` | UC-04, UC-07 / Training Mode | Phân vùng tương đương |
| `UT-E07` | `Tv2ItemAndEconomyTests` | `InventoryRuleEngine_InvalidSlotIndex_ThrowsInvalidPurchaseException` | UC-06 / Bất biến Slot `{0,1}` | Ngoại lệ miền |
| `UT-E08` | `Tv2ItemAndEconomyTests` | `ShopRuleEngine_BvaCoinsEqualsPrice_SucceedsWithZeroBalance` | UC-06 / `coins == price` | BVA biên chính xác |
| `UT-E09` | `Tv2ItemAndEconomyTests` | `ShopRuleEngine_BvaCoinsBelowPrice_FailsWithExpectedVietnameseMessage` | UC-06 / `"Không đủ Xu!"` | BVA biên dưới (`price-1`) |
| `UT-E10` | `Tv2ItemAndEconomyTests` | `ShopRuleEngine_ValidatePurchaseOrThrow_ThrowsOnInvalidItemNegativePriceOrFullStack` | UC-06 / `InvalidPurchaseException` | Ngoại lệ miền |
| `UT-E11` | `Tv2EconomyAndOcpTests` | `ItemEffectRegistry_GuardsInvalidRegistrations_AndSupportsStrategyOverride` | UC-07 / Guard Registry | Ca biên & ghi đè |
| `UT-E12` | `Tv2EconomyAndOcpTests` | `InventoryRuleEngine_AutoEquipPriority_PrefersEmptySlotThenZeroStockSlot` | UC-06 / Auto-Equip Q/E | Thứ tự ưu tiên |
| `UT-E13` | `Tv2EconomyAndOcpTests` | `InventoryRuleEngine_FreeUseMode_AllowsUnlimitedUse_WhileNormalModeDecrementsToZero` | UC-04, UC-07 / Tiêu thụ về 0 | Chuyển trạng thái |
| `UT-E14` | `Tv2EconomyAndOcpTests` | `InventoryRuleEngine_SetEquippedItemOrThrow_RejectsOutOfRangeSlots` | UC-06 / Slot `-1`, `2` | BVA ngoài miền |
| `UT-E15` | `Tv2EconomyAndOcpTests` | `InventoryRuleEngine_MaxStackClamping_AndResetToDefaults` | UC-06 / Reset & kẹp `[0,99]` | Ca biên kho |
| `UT-E16` | `Tv2EconomyAndOcpTests` | `ShopRuleEngine_BoundaryValueAnalysis_ExactCoins_ShortByOne_MaxStackBoundary` | UC-06 / BVA tổng hợp | BVA (`price`, `price-1`, `98->99`) |
| `UT-E17` | `Tv2EconomyAndOcpTests` | `ShopRuleEngine_ValidatePurchaseOrThrow_ThrowsForEveryInvalidCondition` | UC-06 / Bao phủ mọi nhánh lỗi | Phủ nhánh ngoại lệ |

### Nhóm C — Save/Load JSON, Config ngoài build & `HighScoreRanker` (14 Tests)

| Mã | Tệp | Tên phương thức kiểm thử | UC / Luật kiểm chứng | Loại ca kiểm thử |
| :--- | :--- | :--- | :--- | :--- |
| `UT-P01` | `PersistenceAndConfigTests` | `MidMatchSaveService_SaveAndLoadRoundTrip_RestoresAllFieldsExactly` | UC-08 / Save/Load đủ trường | Round-Trip với `FakeClock` |
| `UT-P02` | `PersistenceAndConfigTests` | `MidMatchSaveService_CorruptedJson_ThrowsSaveCorruptedException` | UC-08 / JSON hỏng cú pháp | Fault-Injection |
| `UT-P03` | `PersistenceAndConfigTests` | `MidMatchSaveService_MissingSaveKey_ThrowsSaveCorruptedException` | UC-08 / Thiếu slot lưu | Ngoại lệ miền |
| `UT-P04` | `PersistenceAndConfigTests` | `GameConfigService_ValidJson_ParsesAllShopItemsAndLevels` | UC-03, UC-06 / Đọc JSON chuẩn | Bình thường |
| `UT-P05` | `PersistenceAndConfigTests` | `GameConfigService_OutOfRangeParameter_ThrowsInvalidGameConfigException` | Config / Bất biến miền | Fault-Injection |
| `UT-P06` | `PersistenceAndConfigTests` | `HighScoreRanker_DeduplicatesUsersAndReturnsSortedTopKWithTimeTieBreak` | UC-09 / Khử trùng & Top-K | Thuật toán #2 |
| `UT-P07` | `PersistenceAndConfigTests` | `HighScoreService_RecordAndReload_PersistsRankedBoardAndRejectsCorruptedJson` | UC-09 / Lưu & chống JSON hỏng | Round-Trip + Fault-Injection |
| `UT-P08` | `Tv2PersistenceFaultInjectionTests` | `MidMatchSaveService_ActiveEnemiesRoundTrip_PreservesWaveTransformAndBossPhase` | UC-08 / Bug fix `ce5ff9c` | **Regression Test** |
| `UT-P09` | `Tv2PersistenceFaultInjectionTests` | `MidMatchSaveService_DeleteSave_ClearsSlotAndSubsequentLoadThrows` | UC-08 / Xóa slot lưu | Vòng đời dữ liệu |
| `UT-P10` | `Tv2PersistenceFaultInjectionTests` | `MidMatchSaveService_InvalidDomainState_ThrowsSaveCorruptedException` | UC-08 / `coins<0`, `hp>maxHp` | Fault-Injection Bất biến |
| `UT-P11` | `Tv2PersistenceFaultInjectionTests` | `GameConfigService_MalformedOrInvalidRangeJson_ThrowsInvalidGameConfigException` | Config / JSON lỗi + giá âm | Fault-Injection |
| `UT-P12` | `Tv2PersistenceFaultInjectionTests` | `HighScoreRanker_ModeFilter_KeepsSameUserAcrossModesAndFiltersCleanly` | UC-09 / Lọc theo chế độ | Phân vùng chế độ |
| `UT-P13` | `Tv2PersistenceFaultInjectionTests` | `HighScoreRanker_SanitizesCorruptRecords_AndHandlesEmptyOrZeroTopK` | UC-09 / Lọc bản ghi lỗi | Ca biên `null`/`topK=0` |
| `UT-P14` | `Tv2PersistenceFaultInjectionTests` | `HighScoreRanker_FullTieBreaker_PrefersHigherWaveThenAlphabeticalUsername` | UC-09 / 4 tiêu chí hòa điểm | Total Ordering |

### Nhóm D — Cài đặt Hệ thống & Bản đồ 12 Phím chống trùng (`SettingsAndKeyBindingTests.cs` — 14 Tests)

| Mã | Tên phương thức kiểm thử | UC / Luật kiểm chứng | Loại ca kiểm thử |
| :--- | :--- | :--- | :--- |
| `UT-S01` | `DefaultWasdPreset_Has12DistinctKeys_AndZeroDuplicates` | UC-09 / Preset WASD | Đơn ánh 12 phím |
| `UT-S02` | `ArrowKeysZxPreset_Has12DistinctKeys_AndZeroDuplicates` | UC-09 / Preset Arrow+ZX | Đơn ánh 12 phím |
| `UT-S03` | `TrySetBinding_ValidFreeKey_AppliesAndMaintainsUniqueness` | UC-09 / Đổi phím tự do | Bình thường |
| `UT-S04` | `TrySetBinding_ConflictWithRejectPolicy_BlocksDuplicateAndPreservesBothKeys` | UC-09 / Chính sách `Reject` | Xung đột phím |
| `UT-S05` | `TrySetBinding_ConflictWithSwapPolicy_SwapsAtomicallyAndMaintainsZeroDuplicates` | UC-09 / Chính sách `Swap` | Hoán đổi nguyên tử |
| `UT-S06` | `TrySetBinding_EscapeOnCombatAction_RejectedAsReservedKey` | UC-09 / Bảo vệ `Escape` | Ca biên phím hệ thống |
| `UT-S07` | `TrySetBinding_RebindingPauseAction_RejectedAsLocked` | UC-09 / Khóa `Pause` | Bất biến khóa hành động |
| `UT-S08` | `TrySetBinding_UnsupportedKeyCode_Rejected` | UC-09 / Mã phím không hỗ trợ | Ca biên ngoài tập phím |
| `UT-S09` | `TrySetBinding_SameKeyAsCurrent_ReturnsUnchanged` | UC-09 / Gán lại cùng phím | Ca biên không đổi |
| `UT-S10` | `DeserializeFromCsv_CorruptedDuplicateKeys_AutoSanitizesTo12UniqueKeys` | UC-09 / Phục hồi CSV hỏng | Fault-Injection CSV |
| `UT-S11` | `DetectPreset_RecognizesDefault_ArrowZx_AndCustomAfterRebind` | UC-09 / Nhận diện Preset | Chuyển trạng thái |
| `UT-S12` | `SettingsDataDTO_AudioMuteAndClamp_ComputesExactEffectiveVolumes` | UC-09 / Âm lượng hiệu dụng | BVA `[0,1]` + Mute |
| `UT-S13` | `SettingsDataDTO_DoubleTapAndShakeIntensity_ClampedAndGatedCorrectly` | UC-09 / Kẹp `[0.15, 0.40]` | BVA thông số gameplay |
| `UT-S14` | `SettingsDataDTO_CreateDefault_HasExpectedSafeDefaults` | UC-09 / Cấu hình mặc định | Chuẩn khởi tạo |

---

## 4. Kết quả Kiểm chứng Tự động

| Hạng mục kiểm chứng | Kết quả thực tế trên `main` (`40e4933`) | Ghi chú |
| :--- | :---: | :--- |
| Kiểm tra rò rỉ `using UnityEngine` / `UnityEditor` trong `CorePure` & `CoreUnit` | **0 vi phạm** | Xác minh trực tiếp trên toàn bộ file `.cs` |
| Static Gate (`python -B Tools/verify_project.py` + khóa tài sản R3) | **PASS 100%** | 5 PNG trong `Assets/Sprites/UI/Items/`, 107 PNG trong `SlicedUI/` |
| Bộ CoreUnit thuần C# (TV2: 64 + TV1: 55 + CoreContracts: 3) | **122/122 PASS** | Chạy `< 1 giây`, không phụ thuộc scene |
| Unity EditMode & PlayMode E2E Tests (bao gồm `T5_A06`, `T5_B02`, `T5_B10`, `T5_B16`) | **PASS 100%** | 0 compile error, 0 warning, 0 rò rỉ event |
