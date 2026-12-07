# SƠ ĐỒ TUẦN TỰ (SEQUENCE DIAGRAMS) — SAVE/LOAD, SHOP & VẬT PHẨM TV2

> **Môn học:** MI4090 — Lập trình hướng đối tượng (OOP)  
> **Phụ trách tài liệu:** Thành viên 2 (TV2 — `chinhdinh2210`)  
> **Cơ sở đối chiếu:** `MidMatchSaveManager`, `MidMatchSaveService`, `ShopManager`, `ShopRuleEngine`, `InventoryManager`, `PlayerItemController`, `ItemEffectRegistry`, `BuffStackResolver` trên nhánh `main` (`40e4933`)  

---

## 1. Luồng Lưu & Tải Trận Đấu Giữa Trận (Mid-Match Save / Load & Fault Injection)

Sơ đồ mô tả trọn vẹn 2 pha **Lưu trận** (từ `PauseMenuUI`) và **Tải trận** (xuyên phiên qua `Stickman_DemoScene`), bao gồm cả nhánh xử lý lỗi miền `SaveCorruptedException` khi tệp JSON bị hỏng hoặc bị chỉnh sửa trái phép, đồng thời thể hiện cơ chế khôi phục HP trực tiếp không gọi `TakeDamage` (tránh kích hoạt hiệu ứng đau và cộng Nộ giả `HitRageAmount`).

```mermaid
sequenceDiagram
    actor Player as Người chơi
    participant Pause as PauseMenuUI (PauseUtilityBar)
    participant Mgr as MidMatchSaveManager
    participant Svc as MidMatchSaveService
    participant Codec as GameStateJsonCodec
    participant Store as FileJsonSaveStorage (ISaveStorage)
    participant Scene as Stickman_DemoScene / LevelManager
    participant Hero as BaseCharacter & PlayerItemController

    %% === PHA 1: LƯU TRẬN ===
    rect rgb(232, 245, 233)
        Note over Player,Store: Pha 1 — Lưu trạng thái trận đấu (Save)
        Player->>Pause: Nhấn Esc -> Bấm [LƯU TRẬN]
        Pause->>Mgr: SaveCurrentMatch(out feedback)
        Mgr->>Hero: Thu thập HP, MaxHP, Pos, Rage, Transform, Shield, ExportActiveBuffSnapshots()
        Mgr->>Scene: Thu thập World/Stage/Wave & danh sách EnemyBase/BossBase đang sống
        Mgr->>Svc: SaveState(GameStateDTO, "midmatch_<user>")
        Svc->>Svc: Gán savedAtUtc từ IGameClock & gọi dto.Validate(storageKey)
        Svc->>Codec: Serialize(dto)
        Codec-->>Svc: Chuỗi JSON hợp lệ
        Svc->>Store: WriteAllText("midmatch_<user>", json)
        Store-->>Svc: Ghi tệp thành công
        Svc-->>Mgr: Hoàn tất
        Mgr-->>Pause: true + "Đã lưu trận đấu! (Wave ..., HP ..., Xu ...)"
        Pause-->>Player: Hiển thị thông báo xanh & bật nút [TẢI TRẬN]
    end

    %% === PHA 2: TẢI TRẬN & XỬ LÝ LỖI MIỀN ===
    rect rgb(227, 242, 253)
        Note over Player,Hero: Pha 2 — Tải trận đấu & nhánh Fault-Injection (Load)
        Player->>Pause: Bấm [TẢI TRẬN]
        Pause->>Mgr: TryLoadSavedMatch(out feedback)
        Mgr->>Svc: LoadState("midmatch_<user>")
        Svc->>Store: ReadAllText("midmatch_<user>")
        Store-->>Svc: Chuỗi JSON thô
        Svc->>Codec: DeserializeOrThrow(json, storageKey)
        Codec->>Codec: Kiểm tra cú pháp JSON & gọi dto.Validate(storageKey)

        alt JSON hỏng hoặc vi phạm bất biến (vd: coins < 0, hp > maxHp)
            Codec-->>Svc: throw SaveCorruptedException(storageKey, reason)
            Svc-->>Mgr: Lan truyền SaveCorruptedException
            Mgr->>Mgr: Ghi log cấu trúc [MidMatchSaveManager][SAVE_CORRUPTED]
            Mgr-->>Pause: false + "Tệp lưu trận bị hỏng hoặc sai định dạng!"
            Pause-->>Player: Báo lỗi màu đỏ trên PauseUtilityBar (0 crash)
        else Dữ liệu hợp lệ 100%
            Codec-->>Svc: GameStateDTO hợp lệ
            Svc-->>Mgr: Trả về GameStateDTO
            Mgr->>Mgr: ApplyPreSceneSelectionPrefs(dto) & lưu pendingRestoreState
            Mgr->>Scene: SceneManager.LoadScene("Stickman_DemoScene")
            Scene-->>Mgr: Callback HandleSceneLoaded -> RestoreMatchCoroutine()
            Mgr->>Scene: Khôi phục Xu, Kho 4 item, đúng Wave (Campaign/Endless) & ActiveEnemies/Boss
            Mgr->>Hero: Đặt vị trí, trạng thái biến hình & khôi phục HP trực tiếp (KHÔNG gọi TakeDamage)
            Mgr->>Hero: Đặt chính xác Rage (SetRageExact) & RestoreActiveBuffSnapshots(activeBuffs, shield)
            Hero->>Hero: BuffStackResolver.BuildStatChain -> BaseCharacter.SetStatSource(...)
            Mgr-->>Player: Tiếp tục chiến đấu đúng trạng thái đã lưu
        end
    end
```

---

## 2. Luồng Mua & Trang bị Vật phẩm Q/E tại Cửa hàng (Shop & Inventory)

Sơ đồ thể hiện tương tác giữa `ShopManager` (cùng 4 hàng vật phẩm cuộn dọc `ScrollRect` có `ShopRow_RageElixir` do `MainMenuHighScoreAndShopBootstrap` gắn ở runtime), tầng luật thuần C# `ShopRuleEngine` & `InventoryRuleEngine`, và cơ chế Observer cập nhật giao diện tự động.

```mermaid
sequenceDiagram
    actor Player as Người chơi
    participant UI as ShopPanel (ScrollRect 4 hàng)
    participant Shop as ShopManager
    participant Rule as ShopRuleEngine (CorePure)
    participant Coin as CurrencyManager
    participant Inv as InventoryManager
    participant InvRule as InventoryRuleEngine (CorePure)

    Player->>UI: Chọn mua vật phẩm (vd: Tinh Chất Cuồng Nộ — 40 Xu)
    UI->>Shop: PurchaseItem(ConsumableItemType.RageElixir)
    Shop->>Coin: Đọc CurrentCoins
    Shop->>Inv: Đọc GetOwnedCount(RageElixir) & GetItemPrice(...)
    Shop->>Rule: EvaluatePurchase(itemTypeId=4, name, price=40, coins, owned, maxStack=99)

    alt Không đủ Xu (coins < price) hoặc Kho đầy (owned >= 99)
        Rule-->>Shop: ShopPurchaseResult(Success=false, Message="Không đủ Xu!" / "Kho đã đạt tối đa (99)!")
        Shop->>Shop: Phát sự kiện OnPurchaseResult(type, false, msg)
        Shop-->>UI: Hiển thị thông báo lỗi & giữ nguyên Xu/Kho
    else Giao dịch hợp lệ (coins >= price và owned < 99)
        Rule-->>Shop: ShopPurchaseResult(Success=true, RemainingCoins, NewOwned, Message)
        Shop->>Coin: TrySpendCoins(price)
        Coin-->>Shop: Phát sự kiện OnCoinsChanged(remainingCoins)
        Shop->>Inv: AddItem(RageElixir, 1)
        Inv->>InvRule: AddItem(4, 1) [kẹp trần 99]
        Inv->>InvRule: TryAutoEquipIfSlotAvailable(4, out assignedSlot)
        InvRule-->>Inv: Tự gán vào ô trống/hết hàng (nếu có)
        Inv-->>Shop: Phát sự kiện OnInventoryChanged()
        Shop->>Shop: Phát sự kiện OnPurchaseResult(type, true, msg)
        Shop->>UI: RefreshShopUI() (cập nhật Xu, số lượng sở hữu, badge Q/E)
        UI-->>Player: Hiển thị "Đã mua Tinh Chất Cuồng Nộ! (Sở hữu: N)"
    end

    Note over Player,InvRule: Trang bị thủ công vào phím tắt Q (Slot 0) hoặc E (Slot 1)
    Player->>UI: Nhấn nút [Trang bị Ô Q] trên ShopRow_RageElixir
    UI->>Shop: EquipItemToSlot(SLOT_Q, RageElixir)
    Shop->>Inv: SetEquippedItem(0, RageElixir)
    Inv->>InvRule: TrySetEquippedItem(0, 4)
    Inv-->>Shop: Phát OnInventoryChanged()
    Shop->>UI: RefreshShopUI() (bật Highlight Q, cập nhật SlotQSummaryIcon)
```

---

## 3. Luồng Kích hoạt Vật phẩm trong Trận (Strategy -> GoF Decorator -> Anti-Double-Counting)

Sơ đồ minh họa cách `PlayerItemController` kết hợp **Strategy Pattern** (`ItemEffectRegistry` / `IItemEffect`) với **GoF Decorator** (`BuffStackResolver` -> `BaseCharacter.SetStatSource`) mà không cần sửa `BaseCharacter.cs` và đảm bảo không cộng dồn kép chỉ số.

```mermaid
sequenceDiagram
    actor Player as Người chơi
    participant Input as InputHandler (IInputProvider)
    participant Ctrl as PlayerItemController
    participant Inv as InventoryManager
    participant Reg as ItemEffectRegistry (Strategy)
    participant Eff as Concrete IItemEffect (vd: UltraDivineWaterItemEffect)
    participant Res as BuffStackResolver (Decorator)
    participant Hero as BaseCharacter (TV1)
    participant Vfx as ItemVfxAnimator

    Player->>Input: Nhấn phím Q (hoặc E)
    Input-->>Ctrl: Sự kiện OnItemQEvent
    Ctrl->>Ctrl: Kiểm tra !IsDead && !IsBlocking
    Ctrl->>Inv: GetEquippedItem(SLOT_Q) & GetItemData(type)
    Ctrl->>Reg: Execute(itemTypeId, ItemUseContext)
    Reg->>Eff: CanApply(context) -> ApplyEffect(context)

    alt Không đủ điều kiện (hết hàng / đầy máu với Đậu Thần / đã chết)
        Eff-->>Reg: ItemEffectResult.Rejected(reason)
        Reg-->>Ctrl: Applied = false
        Ctrl-->>Player: Phát OnItemUseFailed(slotIndex), giữ nguyên kho
    else Áp dụng thành công
        Eff-->>Reg: ItemEffectResult(Applied=true, BuffDuration=60s, DMG=1.5x, SPD=1.3x, Rage/s=+2)
        Reg-->>Ctrl: ItemEffectResult
        Ctrl->>Inv: TryConsumeSlot(SLOT_Q) [trừ 1; Training Mode giữ nguyên]
        Ctrl->>Res: ApplyOrRefresh("UltraDivineWater", 60s, 0f, false, inner => new UltraDivineWaterDecorator(inner, 1.5f, 1.3f, 2f))
        Ctrl->>Hero: ActivateUltraWaterBuff(60s, 1f, 1f, 0f) [tham số trung tính chỉ đồng bộ HUD, chống cộng dồn kép]
        Ctrl->>Res: BuildStatChain(BaseStatSource.Default)
        Res-->>Ctrl: Chuỗi IStatSource bọc đầy đủ Decorator đang chạy
        Ctrl->>Hero: SetStatSource(statChain)
        Ctrl->>Vfx: Play(vfxFrames[0..3], duration=60s)
        Ctrl-->>Player: Phát OnItemActivated(slotIndex, type)
    end

    Note over Ctrl,Hero: Vòng lặp mỗi khung hình Update() — Tự động hết hạn & gỡ Decorator
    loop Mỗi frame khi buffResolver.ActiveCount > 0
        Ctrl->>Res: UpdateShield("SpinalFluid", Hero.VirtualShieldHP)
        Ctrl->>Res: Tick(Time.deltaTime)
        opt Có buff hết hạn hoặc vỡ khiên (ActiveCount thay đổi)
            Ctrl->>Res: BuildStatChain(BaseStatSource.Default)
            Res-->>Ctrl: Chuỗi IStatSource sạch (đã gỡ buff hết hạn)
            Ctrl->>Hero: SetStatSource(statChain)
            Ctrl->>Vfx: Dừng VFX của buff đã hết hạn
        end
    end
```
