# PHÂN TÍCH THUẬT TOÁN LÕI PHÂN HỆ TV2

> **Môn học:** MI4090 — Lập trình hướng đối tượng (OOP)  
> **Phụ trách tài liệu:** Thành viên 2 (TV2 — `chinhdinh2210`)  
> **Phạm vi:** 2 thuật toán thuần C# (`0 using UnityEngine;`) trong `Stickman.CorePure`:
> 1. `BuffStackResolver` (`Assets/CorePure/Patterns/Decorators/BuffStackResolver.cs`)
> 2. `HighScoreRanker.RankTopK` (`Assets/CorePure/Rules/Persistence/HighScoreRanker.cs`)

---

## 1. Thuật toán 1 — `BuffStackResolver` (Quản lý Cộng dồn, Làm mới, Hết hạn & Lắp chuỗi Decorator)

### 1.1. Bài toán & Mục tiêu thiết kế
Khi người chơi kích hoạt nhiều vật phẩm buff trong trận (`SpinalFluid`, `UltraDivineWater`, `RageElixir`, hoặc các buff mở rộng theo OCP), hệ thống cần:
- Cho phép cộng dồn nhiều buff **khác loại** cùng lúc (ví dụ vừa có giáp phản đòn `SpinalFluid`, vừa có `x1.5 DMG / x1.3 SPD` từ `UltraDivineWater`, vừa có `+3 Rage/s` từ `RageElixir`).
- **Chống nhân đôi vô hạn** khi dùng lặp lại **cùng một loại buff** (chỉ làm mới thời lượng/giáp về `Max(existing, incoming)`, tuyệt đối không biến `x1.5` thành $1.5 \times 1.5 = 2.25$).
- Tự động gỡ bỏ buff khi hết thời gian `RemainingSeconds <= 0` **hoặc** khi giáp ảo vỡ về `0` (riêng với buff phụ thuộc giáp như `SpinalFluid`).
- Giải quyết nhược điểm cố hữu của GoF Decorator (khó xóa một nút ở giữa chuỗi bọc lồng nhau) bằng cách lưu danh sách phẳng `List<ActiveBuffEntry>` và tái dựng chuỗi sạch $O(n)$ mỗi khi danh sách thay đổi.
- Xuất/khôi phục `List<BuffSnapshotDTO>` nguyên vẹn phục vụ Save/Load giữa trận.

### 1.2. Giả mã chuẩn (Pseudocode)

```text
ALGORITHM BuffStackResolver
STATE:
    activeBuffs : List<ActiveBuffEntry>   // Mỗi phần tử gồm (BuffId, RemainingSeconds, RemainingShield, ExpiresWhenShieldDepleted, DecoratorFactory)

FUNCTION ApplyOrRefresh(buffId, durationSeconds, shieldAmount, expiresOnShieldZero, decoratorFactory):
    IF buffId is null or whitespace THEN THROW ArgumentException
    IF decoratorFactory is null THEN THROW ArgumentNullException
    IF IsNaN(durationSeconds) OR IsInfinity(durationSeconds) OR durationSeconds <= 0 THEN RETURN

    sanitizedShield <- SanitizeNonNegative(shieldAmount)   // NaN/Infinity/<0 -> 0
    IF expiresOnShieldZero AND sanitizedShield <= 0 THEN RETURN

    idx <- FindBuffIndexCaseInsensitive(buffId)            // O(n)
    IF idx >= 0 THEN
        entry <- activeBuffs[idx]
        entry.RemainingSeconds <- MAX(entry.RemainingSeconds, durationSeconds)
        entry.RemainingShield  <- MAX(entry.RemainingShield, sanitizedShield)
        entry.ExpiresWhenShieldDepleted <- expiresOnShieldZero
        entry.DecoratorFactory <- decoratorFactory
    ELSE
        APPEND ActiveBuffEntry(buffId, durationSeconds, sanitizedShield, expiresOnShieldZero, decoratorFactory)

FUNCTION Tick(deltaTime):
    IF IsNaN(deltaTime) OR IsInfinity(deltaTime) OR deltaTime <= 0 OR activeBuffs.Count == 0 THEN RETURN
    FOR i FROM activeBuffs.Count - 1 DOWNTO 0:             // Duyệt ngược để xóa tại chỗ an toàn, không lệch chỉ số
        entry <- activeBuffs[i]
        entry.RemainingSeconds <- entry.RemainingSeconds - deltaTime
        expiredByTime   <- (entry.RemainingSeconds <= 0)
        expiredByShield <- (entry.ExpiresWhenShieldDepleted AND entry.RemainingShield <= 0)
        IF expiredByTime OR expiredByShield THEN
            activeBuffs.RemoveAt(i)

FUNCTION UpdateShield(buffId, remainingShield):
    idx <- FindBuffIndexCaseInsensitive(buffId)            // O(n)
    IF idx < 0 THEN RETURN
    entry <- activeBuffs[idx]
    entry.RemainingShield <- SanitizeNonNegative(remainingShield)
    IF entry.ExpiresWhenShieldDepleted AND entry.RemainingShield <= 0 THEN
        activeBuffs.RemoveAt(idx)

FUNCTION BuildStatChain(baseSource):
    current <- baseSource ?? BaseStatSource.Default
    FOR i FROM 0 TO activeBuffs.Count - 1:                 // O(n)
        current <- activeBuffs[i].DecoratorFactory(current)
    RETURN current

FUNCTION RestoreSnapshots(snapshots, factoryResolver, expiresResolver):
    ClearAll()
    IF snapshots is null OR factoryResolver is null THEN RETURN
    FOR EACH dto IN snapshots:
        IF dto is null OR dto.buffId is empty OR dto.remainingSeconds <= 0 THEN CONTINUE
        factory <- factoryResolver(dto)
        IF factory is null THEN CONTINUE
        expiresOnShieldZero <- (expiresResolver != null) AND expiresResolver(dto.buffId)
        ApplyOrRefresh(dto.buffId, dto.remainingSeconds, dto.remainingShield, expiresOnShieldZero, factory)
```

### 1.3. Phân tích Độ phức tạp & Đánh đổi Thiết kế (Trade-off)

Gọi $n$ là số lượng buff đang đồng thời kích hoạt trên nhân vật (trong game thực tế $n \le 4\text{--}10$):

| Thao tác | Độ phức tạp Thời gian | Bộ nhớ phụ | Ghi chú vận hành thực tế |
| :--- | :---: | :---: | :--- |
| `ApplyOrRefresh` | $O(n)$ | $O(1)$ | Tìm tuyến tính không phân biệt hoa/thường theo `BuffId`; không cấp phát `Dictionary` hay `Enumerator`. |
| `Tick(deltaTime)` | Trung bình $O(n)$ (xấu nhất $O(n^2)$ khi xóa hết từ đầu) | $O(1)$ | Chạy ở 60 FPS với **0 byte rác GC (zero heap allocation)** vì duyệt ngược `for` trên `List<T>`. |
| `UpdateShield` | $O(n)$ | $O(1)$ | Đồng bộ ngay khi nhân vật nhận sát thương vào khiên ảo. |
| `BuildStatChain` | $O(n)$ | $O(n)$ | Chỉ gọi khi `ActiveCount` thay đổi hoặc khi mới kích hoạt/khôi phục buff (KHÔNG gọi mỗi frame). |
| `ExportSnapshots` / `RestoreSnapshots` | $O(n)$ / $O(n^2)$ | $O(n)$ | Chỉ gọi tại sự kiện rời rạc Save/Load trận đấu. |

- **Đánh đổi (W):** Nếu dùng `Dictionary<string, ActiveBuffEntry>` thì tra cứu theo `buffId` đạt $O(1)$, nhưng việc lặp mỗi frame trong `Tick(deltaTime)` và xóa phần tử hết hạn đòi hỏi thêm một danh sách tạm `toRemove` gây cấp phát Heap hoặc mất thứ tự ổn định khi lắp chuỗi Decorator. Với $n$ rất nhỏ ($n \le 10$), mảng liền kề `List<ActiveBuffEntry>` có tính cục bộ bộ nhớ (cache locality) tốt hơn, bảo toàn thứ tự lắp chuỗi xác định và giữ 0 GC trong `Update()`.

### 1.4. Các Ca biên đã khóa bằng Unit Test (`Tv2DecoratorTests` & `Tv2DecoratorBoundaryTests`)
1. `durationSeconds <= 0`, `float.NaN`, `float.PositiveInfinity`: bỏ qua an toàn, không làm hỏng trạng thái `activeBuffs`.
2. `expiresWhenShieldDepleted == true` kèm `shieldAmount <= 0` hoặc `NaN`: không tạo buff "ma" đã vỡ sẵn giáp.
3. `ApplyOrRefresh` cùng `buffId` nhưng khác chữ hoa/thường (`"UltraDivineWater"` vs `"ultradivinewater"`): làm mới thời lượng về `Max`, không tăng `ActiveCount`, không nhân đôi hệ số `1.5 * 1.5`.
4. `UpdateShield("SpinalFluid", 0f)` hoặc số âm/`NaN`: gỡ bỏ ngay buff phụ thuộc giáp trước khi hết 30s, trong khi giữ nguyên các buff độc lập khác (`UltraDivineWater`, `RageElixir`).
5. `Tick(deltaTime)` với `deltaTime <= 0`, `NaN`, `Infinity`: không thay đổi thời gian còn lại; nhiều buff cùng hết hạn trong một lần `Tick` đều bị gỡ sạch trong một lượt duyệt ngược.
6. `RestoreSnapshots`: tự động lọc bản ghi `null`, `buffId` rỗng, `remainingSeconds <= 0` hoặc `factory == null` mà vẫn khôi phục nguyên chuỗi các buff hợp lệ.

---

## 2. Thuật toán 2 — `HighScoreRanker.RankTopK` (Khử trùng lặp & Xếp hạng Top-K Đa tiêu chí)

### 2.1. Bài toán & Mục tiêu thiết kế
Tệp bảng xếp hạng `highscores.json` tích lũy nhiều lượt chơi từ nhiều tài khoản qua cả 2 chế độ Campaign và Endless. Thuật toán cần:
- Lọc sạch bản ghi hỏng/tiêm lỗi (`null`, `score < 0`, `clearTimeSeconds < 0 / NaN / Infinity`).
- Hỗ trợ lọc theo chế độ (`gameModeFilter = null` cho tất cả, `0` cho Campaign, `1` cho Endless).
- **Khử trùng lặp (Deduplication)** theo khóa kép `(username, gameMode)` không phân biệt hoa/thường: mỗi người chơi chỉ xuất hiện tối đa 1 lần trong cùng một chế độ với kỷ lục tốt nhất, nhưng vẫn được giữ riêng kỷ lục ở chế độ khác.
- Sắp xếp xác định tuyệt đối (**Total Ordering**) theo 4 tiêu chí ưu tiên:
  1. `score` **giảm dần** (điểm cao hơn xếp trước).
  2. `clearTimeSeconds` **tăng dần** (hòa điểm thì ai hoàn thành nhanh hơn xếp trước).
  3. `worldOrWaveReached` **giảm dần** (hòa điểm & thời gian thì ai đi sâu hơn xếp trước).
  4. `username` **tăng dần theo bảng chữ cái** (không phân biệt hoa/thường — đảm bảo thứ tự ổn định 100%).
- Cắt đúng tối đa `topK` bản ghi (mặc định `DEFAULT_TOP_K = 10`).

### 2.2. Giả mã chuẩn (Pseudocode)

```text
ALGORITHM HighScoreRanker.RankTopK(rawEntries, topK = 10, gameModeFilter = null)
    result <- empty List<HighScoreEntryDTO>
    IF rawEntries is null OR rawEntries.Count == 0 OR topK <= 0 THEN
        RETURN result

    bestByUserAndMode <- empty HashMap<string, HighScoreEntryDTO> (OrdinalIgnoreCase)

    // Bước 1: Lọc bản ghi hợp lệ, chuẩn hóa & Khử trùng lặp theo (username, gameMode) — O(n)
    FOR i FROM 0 TO rawEntries.Count - 1:
        c <- rawEntries[i]
        IF c is null OR c.score < 0 OR IsNaN(c.clearTimeSeconds) OR IsInfinity(c.clearTimeSeconds) OR c.clearTimeSeconds < 0 THEN
            CONTINUE
        IF gameModeFilter has value AND c.gameMode != gameModeFilter.Value THEN
            CONTINUE

        user <- (c.username is whitespace) ? "Guest" : Trim(c.username)
        sanitized <- Copy(c, username = user, worldOrWaveReached = MAX(1, c.worldOrWaveReached))
        dedupKey  <- user + "|" + sanitized.gameMode

        IF dedupKey NOT IN bestByUserAndMode OR CompareEntries(sanitized, bestByUserAndMode[dedupKey]) < 0 THEN
            bestByUserAndMode[dedupKey] <- sanitized

    // Bước 2: Sắp xếp danh sách duy nhất (m = bestByUserAndMode.Count <= n) bằng IntroSort — O(m log m)
    uniqueEntries <- List(bestByUserAndMode.Values)
    uniqueEntries.Sort(CompareEntries)

    // Bước 3: Cắt lấy đúng Top-K — O(min(K, m))
    takeCount <- MIN(topK, uniqueEntries.Count)
    FOR i FROM 0 TO takeCount - 1:
        result.Add(uniqueEntries[i])

    RETURN result

FUNCTION CompareEntries(a, b):
    IF ReferenceEquals(a, b) THEN RETURN 0
    IF a is null THEN RETURN 1
    IF b is null THEN RETURN -1
    IF b.score != a.score THEN RETURN Compare(b.score, a.score)                   // 1. Score DESC
    IF a.clearTimeSeconds != b.clearTimeSeconds THEN RETURN Compare(a.time, b.time) // 2. Time ASC
    IF b.worldOrWaveReached != a.worldOrWaveReached THEN RETURN Compare(b.wave, a.wave) // 3. Wave DESC
    RETURN CompareIgnoreCase(a.username, b.username)                              // 4. Username ASC
```

### 2.3. Phân tích Độ phức tạp & Đánh đổi Thiết kế (Trade-off)

Gọi $n$ là tổng số bản ghi đầu vào, $m \le n$ là số bản ghi duy nhất sau khi khử trùng theo `(username, gameMode)`, và $K$ là số hạng cần lấy (`topK`, mặc định $10$):

- **Độ phức tạp Thời gian:**
  - Bước 1 (Lọc + Khử trùng bằng `Dictionary` bảng băm): trung bình $O(n)$.
  - Bước 2 (Sắp xếp `List<T>.Sort` sử dụng thuật toán **IntroSort** trong .NET — lai giữa QuickSort, HeapSort và InsertionSort): đảm bảo trường hợp xấu nhất là $O(m \log m) \le O(n \log n)$.
  - Bước 3 (Cắt lát Top-K): $O(\min(K, m))$.
  - **Tổng độ phức tạp thời gian:** $O(n + m \log m) = O(n \log n)$.
- **Độ phức tạp Bộ nhớ phụ:** $O(m) \le O(n)$ cho bảng băm `bestByUserAndMode` và danh sách trung gian `uniqueEntries`.
- **Đánh đổi (W — Khi nào nên đổi thuật toán):**
  - Nếu hệ thống chuyển sang bảng xếp hạng trực tuyến quy mô lớn ($n \ge 10^6$ bản ghi, chỉ cần lấy $K = 10$), giải thuật tối ưu hơn về mặt tiệm cận là dùng **Min-Heap kích thước $K$** kết hợp khử trùng để hạ thời gian sắp xếp xuống $O(n \log K)$ và bộ nhớ xuống $O(m + K)$.
  - Trong phạm vi game offline cục bộ ($n$ chỉ vài chục đến vài trăm lượt chơi và `HighScoreService` luôn lưu gọn tối đa `topK` phần tử sau mỗi lượt ghi), `Dictionary + IntroSort` vừa đủ nhanh (mức micro-giây), đảm bảo tổng thứ tự tuyệt đối, tránh tự cài đặt Heap phức tạp và dễ kiểm thử đơn vị.

### 2.4. Các Ca biên đã khóa bằng Unit Test (`PersistenceAndConfigTests` & `Tv2PersistenceFaultInjectionTests`)
1. Danh sách `null`, rỗng `[]`, hoặc `topK <= 0`: trả về danh sách rỗng `[]`, không ném ngoại lệ.
2. Bản ghi chứa dữ liệu lỗi (`null`, `score < 0`, `clearTimeSeconds < 0`, `NaN`, `Infinity`): bị loại sạch trước khi xếp hạng.
3. Khử trùng không phân biệt hoa/thường (`"Alice"` và `"alice"` trong cùng `gameMode`): chỉ giữ đúng 1 kỷ lục tốt nhất.
4. Cùng một người chơi ở 2 chế độ khác nhau (`Campaign` và `Endless`): giữ cả 2 bản ghi khi `gameModeFilter == null`, và lọc tách biệt chính xác khi truyền `gameModeFilter = 0` hoặc `1`.
5. Chuỗi hòa tiêu chí đầy đủ (`CompareEntries`):
   - Hòa `score` -> ưu tiên `clearTimeSeconds` nhỏ hơn.
   - Hòa cả `score` và `clearTimeSeconds` -> ưu tiên `worldOrWaveReached` cao hơn.
   - Hòa cả 3 tiêu chí -> ưu tiên `username` theo thứ tự chữ cái (A trước B).
6. Tên người chơi rỗng/khoảng trắng và `worldOrWaveReached <= 0`: chuẩn hóa an toàn về `"Guest"` và `1`.
