# Giải thích Chi tiết 28 Slides Báo cáo Tiến độ & Demo — MULTI-DIMENSIONS STICKMAN (MI4090)

Tài liệu đồng hành cùng bộ trình chiếu [Slides_BaoCao_DoAn_MI4090_v2026.pptx](Slides_BaoCao_DoAn_MI4090_v2026.pptx), được biên soạn bám sát **100% cấu trúc `HuongdanXDGame_v2026.pdf`** (**trừ Mục III.3 — Sơ đồ Trạng thái & Tuần tự**, lược bỏ có chủ đích theo phạm vi trình bày) và **Checklist Tự đánh giá (`Checklist_BTL_Game_v2026_TuDanhGia.xlsx`: `8.625 → 8.5 / 10 — Xếp loại A`)**.

Tài liệu giúp cả **TV1 (`tienanh2701`)** và **TV2 (`chinhdinh2210` / `chinhmaiuem`)** nắm chắc:
1. Kịch bản thuyết trình Demo mạch lạc (`7–10 phút` + Live Demo).
2. Toàn bộ ký hiệu UML 2.5 và từ điển viết tắt A–Z xuất hiện trên slides.
3. Ý tưởng thiết kế, ý nghĩa đối chiếu 2 chiều (`A ↔ B`) ↔ mã nguồn thật và câu dẫn ngắn cho từng slide từ **Slide 1 → Slide 28**.

---

## PHẦN A — LỘ TRÌNH & KỊCH BẢN THUYẾT TRÌNH DEMO (7–10 PHÚT)

Trong buổi **Thuyết trình Demo**, nhóm trình bày theo đúng mạch 5 bước của `HuongdanXDGame_v2026.pdf`, giữ tốc độ nhanh ở phần phân tích nền và dừng sâu ở **Khảo sát (Mục I.1), UML (Mục III.1–III.2), GoF & Live OCP (Mục III.4–III.5), Kiến trúc 3 tầng (Mục IV.1), Kiểm thử & Clean-Room (Mục V)** cùng **Tự đánh giá tiến độ**:

1. **Chặng 1 — Giới thiệu & Khảo sát Game Tham khảo (1.5 phút | Slide 1 → Slide 4):**
   - **Slide 1–2:** Nêu đề tài **MULTI-DIMENSIONS STICKMAN**, quy mô `172` file `.cs` (`60 CorePure`), `14 PCU`, `256/256 PASS`, và chiếu ảnh 3 Heroes (kèm dạng biến hình) + 3 Worlds.
   - **Slide 3 (Mục I.1):** Trình bày ngắn bảng khảo sát từ **Stickman Fighter 5**, game **Dragon Ball (GameVui, Game24h)**, và game **Naruto (GameVui, Game24h, Y8)** → chỉ rõ lý do kế thừa cơ chế Beat 'Em Up stickman + thanh Nộ + bộ phím 2D, đồng thời khắc phục nhược điểm gắn cứng logic của web game bằng kiến trúc `Stickman.CorePure`.
   - **Slide 4–7 (Mục I.2 & II):** Đi nhanh qua 4W+1H, Cây chức năng `F1.1–F1.4` (`14 PCU`), Từ điển thực thể và 4 nhóm Thuật toán có Giả mã + `O(·)` + Ca biên.
2. **Chặng 2 — Trọng tâm Kiến trúc OOP, UML & GoF (3 phút | Slide 8 → Slide 16 — Trừ Mục III.3):**
   - **Slide 8–11 (Mục III.1):** Nhấn mạnh đã chủ động bỏ Mục III.3 theo phạm vi, dùng Slide 8 tổng quan `172` files `.cs` rồi giới thiệu **3 sơ đồ lớp UML 3 ngăn nối vuông góc**: *Slide 9* (`Runtime Combat & Enemies/Bosses`), *Slide 10* (`Stickman.CorePure` — GoF/Rules/Settings/Exceptions), *Slide 11* (`Level, Economy, Auth, Audio/Settings & UI`).
   - **Slide 12 (Mục III.2):** Giải thích 6 ký hiệu mũi tên vector UML khớp 1-1 xuống C# và lý do phân biệt `Abstract` vs `Interface`, `Composition` (`♦—`) vs `Aggregation` (`◊—`).
   - **Slide 13–16 (Mục III.4–III.5):** Tổng hợp **6 GoF Patterns trên đủ 3 nhóm** (*Observer, Template Method, Strategy, Factory Method, Decorator, Adapter*); phân biệt Object Pool/Singleton là cơ chế bổ trợ; minh họa kịch bản **Live OCP** tại chỗ (TV1 thêm `IAIStrategy`, TV2 thêm `StatDecoratorBase`/`IItemEffect` — `0` sửa lớp cũ).
3. **Chặng 3 — Giao diện, Dữ liệu, Kiến trúc 3 tầng & SOLID (1.5 phút | Slide 17 → Slide 22):**
   - **Slide 17–18 (Mục III.6–III.8):** Chiếu sơ đồ luồng màn hình, tích hợp `56` clip âm thanh `.ogg`, `SettingsModalUI` chỉnh âm + rebind `12` phím 1-to-1 (`KeyBindingMap`), cấu trúc JSON Auth + `GameStateDTO`.
   - **Slide 19–22 (Mục IV.1–IV.5):** Nhấn mạnh cú nhảy vọt tách **`60/60` file `Stickman.CorePure` đạt `0 using UnityEngine`**, xóa ép kiểu `is/as` qua `ICombatTargetProfile`/`IFreezable`, cây `5 Custom Exceptions`, cây thư mục Clean-Room và kiểm tra **Roslyn `-warn:4 -warnaserror+` Exit = 0**.
4. **Chặng 4 — Kiểm thử `256/256`, Clean-Room Build, Tự đánh giá `8.5 (A)` & Live Demo (2.5 phút | Slide 23 → Slide 28):**
   - **Slide 23–24 (Mục V):** Chiếu kết quả `148/148 EditMode` (`87` CoreUnit + `61` EditMode) + `108/108 PlayMode` = **`256/256 PASS`**, `42` Git commits, và pipeline 1 lệnh `Tools\build_cleanroom.ps1` build Win64 `.exe` ra ngoài repo (`..\BuildOutput\`).
   - **Slide 25–28 (Checklist MI4090):** Biểu đồ tiến bộ **`4.50 → 8.625 → 8.5 / 10 (Loại A)`** (`PASS` cả 2 cổng), minh bạch 3 đầu việc hoàn thiện nốt trước chung kết, rồi mở trực tiếp bản build Win64 & Test Runner cho thầy/cô trải nghiệm.

---

## PHẦN B — BẢNG TRA CỨU KÝ HIỆU UML & TỪ VIẾT TẮT (A–Z)

### B.1. Ký hiệu trong Sơ đồ Lớp UML 2.5 (Slides 9, 10, 11, 12, 14, 15, 16)

| Ký hiệu | Tên gọi tiếng Anh / Việt | Ý nghĩa chính xác khi đọc Sơ đồ & Code C# |
| :--- | :--- | :--- |
| `+` | `public` (Công khai) | Thành phần truy cập được từ mọi lớp/assembly khác. |
| `#` | `protected` (Bảo vệ) | Chỉ chính lớp đó và các lớp con kế thừa (`: BaseCharacter`, `: EnemyBase`) mới truy cập được. |
| `-` | `private` (Riêng tư) | Đóng gói hoàn toàn bên trong nội bộ lớp (`- bindings`, `- currentRageExact`). |
| `<<interface>>` | Giao diện hợp đồng | Chỉ khai báo chữ ký thuộc tính/hàm, không chứa cài đặt chi tiết. |
| `<<abstract>>` | Lớp trừu tượng | Khung chuẩn chứa phần dùng chung + các hàm `abstract`/`virtual` (in nghiêng) để lớp con `override`. |
| `<<struct>>` | Kiểu dữ liệu giá trị | Dữ liệu gọn nhẹ truyền theo giá trị (ví dụ `DamageData`). |
| `<<ScriptableObject>>` | Tài nguyên dữ liệu Unity | Asset `.asset` lưu chỉ số nhân vật/quái/màn tách khỏi mã nguồn. |
| `<<contract>>` | Hợp đồng kiến trúc | Liên kết theo giao diện chuẩn (`AudioManager ..> IAudioService`). |
| *Chữ in nghiêng* | `abstract` / hợp đồng interface | Phương thức trừu tượng hoặc hàm interface cần lớp con hiện thực. |
| Đường liền + Tam giác rỗng | **Inheritance** (Kế thừa Is-A) | `GokuController : BaseCharacter`, `KamikazeCreep : MeleeCreep`. Tam giác chỉ về **lớp cha**. |
| Đường đứt + Tam giác rỗng | **Realization** (Thực thi) | Lớp cài đặt cam kết của Interface (`EnemyBase : ..., IDamageable`). Tam giác chỉ về **Interface**. |
| Đường liền + Thoi **đặc** (`♦—`) | **Composition** (Hợp thành chặt) | Chủ thể *sở hữu vòng đời* bộ phận (`AccountManager ♦— AccountSaveDatabase`, `MechaBossController ♦—3 BossPartHitbox`). |
| Đường liền + Thoi **rỗng** (`◊—`) | **Aggregation** (Tụ hợp lỏng) | Kho chứa giữ tham chiếu tới phần tử tồn tại độc lập (`AIStrategyRegistry ◊—* IAIStrategy`, `StatDecoratorBase ◊—1 IStatSource`). |
| Đường liền + Mũi tên mở (`——>`) | **Association** (Liên kết) | Lưu thành Field tham chiếu trong lớp (`BaseCharacter ——0..1 CharacterStatsSO`, `EnemyBase ——1 IAIStrategy`). |
| Đường đứt + Mũi tên mở (`..>`) | **Dependency** (Phụ thuộc tạm) | Dùng qua tham số/kiểu trả về cục bộ hoặc ném lỗi (`<<uses>>`, `<<creates>>`, `<<observe>>`). |
| `1`, `3`, `0..1`, `*`, `0..*` | **Multiplicity** (Bội số) | Số lượng liên kết ở đầu kia: `1` (đúng 1), `3` (3 bộ phận Mecha), `0..1` (null hoặc 1), `*`/`0..*` (0 hoặc nhiều). |

---

### B.2. Từ điển Từ Viết tắt (A–Z)

| Viết tắt | Nghĩa đầy đủ | Giải thích ngắn trong ngữ cảnh đồ án |
| :--- | :--- | :--- |
| **4W+1H** | Who – What – Where – When – How | 5 câu hỏi khung khảo sát bài toán game theo `HuongdanXDGame_v2026.pdf`. |
| **AAA** | Arrange – Act – Assert | Cấu trúc 3 bước chuẩn của 1 hàm Unit Test. |
| **AABB** | Axis-Aligned Bounding Box | Hộp chữ nhật song song trục dùng trong kiểm tra va chạm & sinh bục nhảy không đè. |
| **AI** | Artificial Intelligence | Trí tuệ nhân tạo điều khiển Creeps, Elites và 3 Boss đa pha (`IAIStrategy`). |
| **AOE** | Area Of Effect | Đòn đánh/vụ nổ gây sát thương diện rộng trên một vùng. |
| **Asmdef** | Assembly Definition (`.asmdef`) | Cấu hình Unity chia biên dịch độc lập (`Stickman.CorePure.asmdef` bật `noEngineReferences: true`). |
| **BGM / SFX** | Background Music / Sound Effects | Nhạc nền (`6` clip `.ogg`) và Hiệu ứng âm thanh chiến đấu/UI (`50` clip `.ogg`). |
| **BVA** | Boundary Value Analysis | Kỹ thuật phân tích giá trị biên khi viết test (Nộ `0/10/20/30`, kho trần `99`, HP `[0..Max]`). |
| **BXH** | Bảng Xếp Hạng (High Score) | Danh sách điểm cao/kỷ lục trận đấu (`HighScoreRanker` trên nhánh TV2). |
| **CI** | Continuous Integration | Tích hợp liên tục (kiểm tra tự động bằng Roslyn & Test Runner). |
| **CircleCast** | Swept Circle Collision Cast | Chiếu hình tròn dọc quỹ đạo đạn trong `Projectile` để chống xuyên vật cản tốc độ cao (tunneling). |
| **CSV / JSON** | Comma-Separated Values / JavaScript Object Notation | Định dạng lưu chuỗi 12 phím trong `PlayerPrefs` (`CSV`) và hồ sơ/cấu hình (`JSON`). |
| **DI / DIP** | Dependency Injection / Dependency Inversion Principle | Tiêm phụ thuộc qua Constructor/hàm & Nguyên lý Đảo ngược phụ thuộc (chữ **D** trong SOLID). |
| **DR** | Damage Reduction | Giảm sát thương phần trăm (Endless từ Wave 20+ tăng DR quái, giới hạn max 25%). |
| **DRY** | Don't Repeat Yourself | Không lặp mã nguồn — gom khung chung vào `BaseCharacter`, `EnemyBase`, Rule Engines. |
| **DTO** | Data Transfer Object | Đối tượng dữ liệu thuần trung gian giữa Unity Adapter và CorePure (`CombatDamageInput`, `GameStateDTO`, `SettingsDataDTO`). |
| **E2E** | End-to-End | Kiểm thử xuyên luồng thực tế từ Menu đến Combat và Kết thúc màn (`108` PlayMode E2E Tests). |
| **EMP** | Electromagnetic Pulse | Trụ xung điện từ trong World 3 làm tê liệt Mecha Boss (`TriggerEmpParalysis`). |
| **EP** | Equivalence Partitioning | Phân hoạch tương đương các miền đầu vào hợp lệ / không hợp lệ để thiết kế ca test. |
| **FPS** | Frames Per Second | Số khung hình/giây (target `60` FPS ổn định nhờ `deltaTime` & `CombatObjectPool`). |
| **FSM** | Finite State Machine | Máy trạng thái hữu hạn của nhân vật (`CharacterState`) và kẻ địch (`EnemyState`). |
| **GC** | Garbage Collector | Bộ thu gom rác C# — dùng `CombatObjectPool`, `HitSparkManager`, `DamagePopupManager` để tránh khựng hình (`GC spike`). |
| **GDD** | Game Design Document | Tài liệu đặc tả thiết kế game (luật chơi, màn chơi, thực thể). |
| **GoF** | Gang of Four | 4 tác giả cuốn *Design Patterns* kinh điển (23 mẫu thiết kế chuẩn OOP, chia 3 nhóm). |
| **GUID** | Globally Unique Identifier | Mã định danh dài 32 ký tự trong file `.meta` giúp Unity giữ liên kết Asset/Scene. |
| **HUD** | Heads-Up Display | Giao diện hiển thị trực tiếp trong trận (HP, Nộ 3 vạch, ô vật phẩm Q/E, Boss bar). |
| **ISP** | Interface Segregation Principle | Nguyên lý tách Interface nhỏ gọn chuyên biệt (chữ **I** trong SOLID — `7` CorePure interfaces). |
| **KPI** | Key Performance Indicator | Chỉ số đo lường cốt lõi của đồ án (`172 .cs`, `14 PCU`, `256/256 PASS`, `8.5/10`). |
| **LSP** | Liskov Substitution Principle | Nguyên lý thay thế Liskov (chữ **L** trong SOLID — bỏ ép kiểu `is/as`, dùng `MockStatSource` thay `IStatSource`). |
| **MI4090** | Học phần Lập trình Hướng đối tượng | Mã môn học và bộ Checklist đánh giá BTL ĐHBK Hà Nội (K69). |
| **Mock / Stub / Spy** | Test Doubles | Đối tượng giả lập kiểm thử cô lập (`MockStatSource`, `StubInputProvider`, `SpyAudioService`, `InMemorySaveStorage`). |
| **OCP** | Open / Closed Principle | Nguyên lý Mở để mở rộng – Đóng với sửa đổi mã cũ (chữ **O** trong SOLID). |
| **PCU** | Playable Content Unit | Đơn vị nội dung chơi được (`12` màn Campaign + Endless + Training = `14 PCU`). |
| **PR** | Pull Request | Yêu cầu review và gộp nhánh trên GitHub (`origin/main` PR #6, `feat/tv2-save-config-exceptions`). |
| **Q&A** | Questions & Answers | Hỏi đáp & vấn đáp bảo vệ chéo TV1 ↔ TV2. |
| **Roslyn** | Trình biên dịch C# chính thức | Được `Tools/verify_project.py` gọi với cờ `-warn:4 -warnaserror+` kiểm tra 0 lỗi/0 cảnh báo. |
| **SHA-256** | Secure Hash Algorithm 256-bit | Hàm băm mật khẩu một chiều + 16-byte salt lưu trong `stickman_accounts.json`. |
| **SO** | `ScriptableObject` | Lớp dữ liệu `.asset` cấu hình thông số nhân vật/quái/màn/vật phẩm ngoài mã nguồn (`32` SO cốt lõi). |
| **SOLID** | SRP – OCP – LSP – ISP – DIP | 5 nguyên lý nền tảng thiết kế hướng đối tượng. |
| **SRP** | Single Responsibility Principle | Nguyên lý đơn trách nhiệm: mỗi lớp đảm nhận 1 trách nhiệm duy nhất (chữ **S** trong SOLID). |
| **SSJ** | Super Saiyan | Trạng thái biến hình của nhân vật `Goku` khi đạt đủ 30 Nộ. |
| **TV1 / TV2** | Thành viên 1 / Thành viên 2 | TV1 (`tienanh2701`: Core Combat/AI/Modes) & TV2 (`chinhdinh2210`/`chinhmaiuem`: Economy/Decorators/Auth/Audio/UI). |
| **UC** | Use Case | Ca sử dụng mô tả luồng tương tác người chơi ↔ hệ thống (`12` UC). |
| **UML** | Unified Modeling Language | Ngôn ngữ mô hình hóa hướng đối tượng chuẩn 2.5. |
| **VFX** | Visual Effects | Hiệu ứng hình ảnh trong trận (`HitSparkManager`, `DashVfxManager`, `DamagePopupManager`). |
| **W** | Architectural Trade-off | Đánh đổi kỹ thuật: cái *được* và cái *mất* khi chọn kiến trúc/Pattern (tránh over-engineering). |
| **Win64** | Windows 64-bit Standalone | Bản thực thi `.exe` chạy độc lập trên Windows không cần mở Unity Editor. |

---

## PHẦN C — GIẢI THÍCH CHI TIẾT TỪNG SLIDE (SLIDE 1 → SLIDE 28)

### Slide 1 — Trang bìa (`Cover`)
- **Ý tưởng & Bám sát PDF:** Mở đầu đúng chuẩn HUST/FAMI, xác định rõ tên game **MULTI-DIMENSIONS STICKMAN**, môn học **MI4090 (K69)**, quy mô **Nhóm 02 người**, phạm vi **Bám sát Hướng dẫn (Trừ Mục III.3)** và 4 chỉ số thật ngày `25–26/11`: `172 Files .cs` (`60 CorePure`), `14 PCU & Assets`, `6 GoF Patterns`, `256/256 Tests PASS — 8.5/10 (A)`.
- **Viết tắt trên slide:** `OOP`, `MI4090`, `PCU`, `GoF`, `OCP`, `PASS`, `TV1/TV2`, `E2E`.
- **Nói nhanh khi Demo:** *"Kính chào thầy cô, nhóm 2 thành viên chúng em xin báo cáo tiến độ Demo đồ án MI4090 với game hành động 2D MULTI-DIMENSIONS STICKMAN. Báo cáo bám sát tài liệu hướng dẫn 2026 trừ mục III.3, kết hợp khảo sát các game Stickman/Anime thực tế và tái cấu trúc kiến trúc OOP đạt mức tự đánh giá 8.5/10."*

### Slide 2 — Tổng quan Lộ trình 5 Bước & Giới thiệu Sản phẩm (PDF Tr.2–3)
- **Ý tưởng & Bám sát PDF:** Tái hiện nguyên cấu trúc **5 Bước xây dựng Game** từ trang 2 PDF (*Khảo sát → Phân tích → Thiết kế (bỏ III.3) → Cài đặt Core/SOLID → Kiểm thử/Clean-Room*), gắn trạng thái **ĐẠT** thực tế của từng bước kèm ảnh trực quan 3 Heroes (thường + biến hình) và 3 bản đồ Thế giới.
- **Viết tắt:** `PCU`, `UC`, `GoF`, `SOLID`, `PASS`, `WIN64`, `SSJ`.
- **Nói nhanh khi Demo:** *"Nhóm đi trọn 5 bước từ khảo sát đến Clean-Room Build. Như thầy cô thấy ở nửa dưới, sản phẩm có 3 nhân vật Goku, Eren, Diend — mỗi nhân vật đều biến hình khi đủ 30 Nộ — chiến đấu trên 3 thế giới Thành Trost, Hành tinh Namek và Đại sảnh Mecha."*

### Slide 3 — Mục I.1: Khảo sát Game Tham khảo & Định vị Đề tài (PDF Tr.4–5)
- **Ý tưởng & Bám sát PDF:** Đáp ứng trực tiếp yêu cầu khảo sát bài toán thực tế trước khi làm GDD: đối chiếu bảng 4 dòng giữa **Stickman Fighter 5**, **các game Dragon Ball trên GameVui & Game24h**, **các game Naruto trên GameVui, Game24h & Y8** với **MULTI-DIMENSIONS STICKMAN**.
- **Ý nghĩa kỹ thuật:** Giải thích rõ nhóm **kế thừa gameplay hấp dẫn** (combat nhịp nhanh stickman, tích Ki/Nộ biến hình Super Saiyan, bộ phím 2D trực quan + hỗ trợ đồng minh) nhưng **đột phá hoàn toàn về kỹ thuật** (không nhúng cứng logic vào script web như các game Flash/HTML5 tham khảo, mà tách `Stickman.CorePure` + `6 GoF Patterns` + `12` phím rebind + `32` ScriptableObject).
- **Viết tắt:** `2D`, `Ki/Nộ`, `SSJ`, `AI`, `VFX`, `PCU`, `CorePure`, `GoF`, `OCP`.
- **Nói nhanh khi Demo:** *"Qua khảo sát Stickman Fighter 5 cùng loạt game Dragon Ball, Naruto trên GameVui, Game24h và Y8, chúng em thấy game web rất cuốn ở nhịp đánh, chiêu biến hình và bộ phím quen tay nhưng hạn chế ở sân đấu đơn điệu và mã nguồn đóng cứng khó mở rộng. Vì vậy nhóm thiết kế 3 thế giới với 14 PCU trên nền kiến trúc Pure C# tách khỏi Unity."*

### Slide 4 — Mục I.2: Mô hình 4W+1H, Luật chơi & Game Loop (PDF Tr.5–7)
- **Ý tưởng & Bám sát PDF:** Tái sử dụng bố cục 4W+1H chuẩn của slides cũ (trang 3), nâng cấp hoàn toàn theo code 25/11: 5 câu hỏi **WHO – WHAT – WHERE – WHEN – HOW**, chu kỳ Game Loop 4 pha (`Input → Update(dt) → Physics & Rules → Render/Audio`) và kiểm tra đủ 4 Output A–D của bước Khảo sát.
- **Viết tắt:** `4W+1H`, `FSM`, `AABB/CircleCast`, `SHA-256`, `DTO`, `PCU`, `SFX/BGM`.
- **Nói nhanh khi Demo:** *"Toàn bộ luật chơi trong 4W+1H đều có lớp thực thi tương ứng như DamageCalculator, RageRuleEngine, KeyBindingMap, không có luật ẩn. Vòng lặp game chạy theo deltaTime và FixedUpdate giúp vật lý va chạm ổn định trên mọi máy."*

### Slide 5 — Mục II.1: Cây Phân cấp Chức năng, Use Case & 14 PCU (PDF Tr.8–11)
- **Ý tưởng & Bám sát PDF:** Nâng cấp trực tiếp Slide 4 cũ: bên trái vẽ **4 nhánh chức năng `F1.1–F1.4`** gắn nhãn phân công `[TV1]` / `[TV2]`; bên phải ánh xạ 1-1 `12 Use Cases` & `14 PCU` vào 4 Unity Scenes/Modals và bảng đối chiếu định mức nhóm 2 người (`F1.1.3` Settings Âm thanh & 12 phím đã đạt).
- **Viết tắt:** `UC`, `PCU`, `TV1/TV2`, `SHA-256`, `JSON`, `BXH`.
- **Nói nhanh khi Demo:** *"Nhóm phân rã 4 cụm chức năng và 12 Use Case rõ ràng trên 4 Scene/Modal, trong đó TV1 phụ trách F1.2–F1.4 (Combat, 12 màn, Endless, Training) còn TV2 phụ trách F1.1–F1.3 (Menu, Auth, Shop, Items, Audio & Settings)."*

### Slide 6 — Mục II.2: Từ điển Thực thể Trò chơi, Thuộc tính & Bất biến (PDF Tr.12)
- **Ý tưởng & Bám sát PDF:** Nâng cấp Slide 5 cũ theo quy chuẩn Từ điển Thực thể (PDF Tr.12): tách rõ **Pure Domain Rules**, **Concrete Players & Combat**, **Enemies/Bosses/Hazards**, **Managers/Audio/UI** và **DTOs/SO/Enums**, ghi rõ thuộc tính + bất biến (`0 <= HP <= MaxHP`, `0 <= Rage <= 30`, `MaxStack = 99`, `12` phím song ánh 1-1).
- **Viết tắt:** `SRP`, `DTO`, `SO`, `HP`, `VFX`.
- **Nói nhanh khi Demo:** *"Số lượng lớp thực thể có hành vi và bất biến vượt xa ngưỡng tối thiểu 15 lớp của rubric, không dùng biến toàn cục hay mảng rời rạc thay lớp OOP."*

### Slide 7 — Mục II.3: Thuật toán Chơi & AI — Giả mã, O(·) & Ca biên (PDF Tr.13)
- **Ý tưởng & Bám sát PDF:** Khắc phục thiếu sót của bản cũ (*thiếu giả mã & ca biên*) bằng lưới 2×2 chứa **Giả mã (Pseudocode)**, độ phức tạp `O(·)` và xử lý biên cụ thể cho 4 cụm thuật toán cốt lõi: `DamageCalculator + Hitbox CircleCast`, `IAIStrategy (Easy/Normal/Hard)`, `Endless Wave Scaling + 6-Pass Platform Relaxation`, và `KeyBindingMap.TryRebind 1-to-1 + BuffStackResolver`.
- **Viết tắt:** `AI`, `O(1)/O(k)`, `BVA`, `DR`, `NaN`.
- **Nói nhanh khi Demo:** *"Cả 4 cụm thuật toán chính đều được viết giả mã chuẩn, phân tích độ phức tạp O(1) hoặc O(k) và xử lý các ca biên như tốc độ đạn gây tunneling, target chết giữa đòn, hay gán phím trùng ở Settings."*

### Slide 8 — Mục III.1 (Tổng quan): Bản đồ Phân nhóm Lớp Thực tế (PDF Tr.14–16 — Bỏ III.3)
- **Ý tưởng & Bám sát PDF:** Tái sử dụng phong cách bản đồ phân nhóm 4 cột màu của Slide 7 cũ (`diag_slide07_packages.png`), nâng cấp lên **`172` files `.cs`** (`60` CorePure + `101` Runtime + `11` Editor) & `31` Test files trong sơ đồ 300 DPI `diag_v2_packages.png`, kèm banner nhắc rõ **chủ động bỏ qua Mục III.3**.
- **Viết tắt:** `UML`, `ISP`, `DIP`, `DTO`, `VFX`, `GoF`.
- **Nói nhanh khi Demo:** *"Từ đây nhóm trình bày Mục III trọng tâm thiết kế OOP và lược bỏ Mục III.3 theo yêu cầu. Toàn bộ dự án có 172 script C#, trong đó lõi CorePure 60 file đạt 0% phụ thuộc UnityEngine."*

### Slide 9 — Mục III.1 (UML 1/3): Biểu đồ Lớp 3 Ngăn — Characters, Combat & Enemies
- **Ý tưởng & Bám sát PDF:** Giữ nguyên tinh thần **UML 3 ngăn (Tên – Thuộc tính – Phương thức) nối đường vuông góc 90°** theo ảnh mẫu của bạn (`diag_uml_runtime.png`), sửa chính xác tên interface `Projectile : IPoolableCombatObject`. Cho thấy 2 phân hệ Runtime giao tiếp lỏng qua **`<<interface>> IDamageable`**, và `MechaBossController`/`TetherBossController` sở hữu chặt `BossPartHitbox`/`CrystalCore`.
- **Viết tắt:** `UML`, `FSM`, `SSJ`, `AI`, `SO`.
- **Nói nhanh khi Demo:** *"Đây là sơ đồ lớp 3 ngăn tầng Runtime: bên trái là cây BaseCharacter với Template Method và các helper InputHandler, RageManager, Hitbox, Projectile; bên phải là 13+ Enemy và 3 World Boss nối chung qua cầu IDamageable."*

### Slide 10 — Mục III.1 (UML 2/3): Biểu đồ Lớp 3 Ngăn — `Stickman.CorePure` (0% Unity)
- **Ý tưởng & Bám sát PDF:** Trình bày nửa kiến trúc mới nằm hoàn toàn trong `Stickman.CorePure` (`diag_uml_corepure.png`): **Decorator** (`IStatSource` / `StatDecoratorBase` / 3 buff), **AI Strategy** (`IAIStrategy`), **Factory Method** (`WorldEnemyFactory`), **Item Strategy** (`IItemEffect`), Pure Rule Engines, `KeyBindingMap` (`12` actions), `IAudioService <<contract>> AudioManager` và cây **5 Exceptions** gốc `StickmanGameException`.
- **Viết tắt:** `CorePure`, `GoF`, `BVA`, `DTO`, `<<contract>>`.
- **Nói nhanh khi Demo:** *"Slide 10 là nửa kiến trúc CorePure hoàn toàn không có using UnityEngine. Nổi bật là cây Decorator bọc lớp IStatSource của TV2 và cây Strategy/Factory của TV1 nối trực tiếp với DamageCalculator."*

### Slide 11 — Mục III.1 (UML 3/3): Biểu đồ Lớp 3 Ngăn — Level, Economy, Auth, Audio & UI
- **Ý tưởng & Bám sát PDF:** Nâng cấp `diag_slide09_uml_systems.png` cũ thành `diag_v2_uml_systems.png` đầy đủ theo mã nguồn 25/11: bổ sung **`CombatObjectPool`**, **`AudioManager` (56 `.ogg`)**, **`GameSettingsManager` (`KeyBindingMap 12`)**, **`SettingsModalUI`**, liên kết với `StageManager`, `LevelManager`, `Shop/Inventory`, `AccountManager` và cụm **Observer HUD**.
- **Viết tắt:** `SO`, `SHA-256`, `HUD`, `UI`, `BGM/SFX`.
- **Nói nhanh khi Demo:** *"Slide 11 khép lại bộ sơ đồ lớp hệ thống gồm quản lý màn chơi 14 PCU, Object Pool, Economy/Shop, Auth SHA-256, Audio/Settings và các màn hình UI Observer."*

### Slide 12 — Mục III.2: 6 Quan hệ UML 2.5, Ký hiệu Vector & Vòng đời (PDF Tr.17)
- **Ý tưởng & Bám sát PDF:** Dùng bảng cố định tọa độ (`fixed-geometry`) gắn **6 ảnh mũi tên vector chuẩn** trùng 100% với nét vẽ trên Slides 9–11, đối chiếu từng quan hệ xuống cú pháp C# thật và giải thích câu hỏi vấn đáp kinh điển: *tại sao dùng `Abstract` vs `Interface` và `Composition ♦—` vs `Aggregation ◊—`*.
- **Viết tắt:** `UML`, `Is-A`, `LSP`, `SO`, `DI`.
- **Nói nhanh khi Demo:** *"Cả 6 quan hệ UML trên sơ đồ đều ánh xạ 1-1 sang mã nguồn: chẳng hạn AccountManager khởi tạo new() AccountSaveDatabase bên trong nên là Composition thoi đặc; còn StatDecoratorBase nhận IStatSource từ ngoài nên là Aggregation thoi rỗng."*

### Slide 13 — Mục III.4 (Tổng quan): 6 Design Patterns GoF Đủ 3 Nhóm (PDF Tr.19)
- **Ý tưởng & Bám sát PDF:** Nâng cấp Slide 11 cũ (khi mới có 2 GoF) lên **đủ 6 GoF Patterns trên cả 3 nhóm** (*Behavioral: Observer, Template Method, Strategy; Creational: Factory Method; Structural: Decorator, Adapter*), đồng thời tách bạch `CombatObjectPool` & `Singleton` là cơ chế bổ trợ để bảo đảm chuẩn học thuật Checklist 4.6.
- **Viết tắt:** `GoF`, `TV1/TV2`, `OCP`, `FPS`, `GC`.
- **Nói nhanh khi Demo:** *"Nhóm áp dụng đủ 6 mẫu GoF trên cả 3 nhóm, trong đó Strategy, Decorator, Factory và Observer đóng vai trò cầu nối trực tiếp giúp TV1 và TV2 không đụng file code của nhau."*

### Slide 14 — Mục III.4–III.5 (Pattern 1/3): Observer Pattern — C# Event Bus
- **Ý tưởng & Bám sát PDF:** Tái sử dụng bố cục `diag_slide12_observer.png` thành `diag_v2_observer.png`, bổ sung Subject `GameSettingsManager` & Observer `AudioManager`/`SettingsModalUI`, đồng thời ghi nhận đã sửa xong lỗi rò rỉ lambda cũ tại `GameUIManager.BindBoss` (`UnbindLegacyBoss()`).
- **Viết tắt:** `GoF`, `HUD`, `UI`, `W`.
- **Nói nhanh khi Demo:** *"Observer giúp lõi Combat và Economy chỉ cần Invoke sự kiện Action mà không cần biết tới UI. Khi tắt cảnh hoặc ứng dụng, Observer hủy đăng ký -= có HasInstance guard tránh rò rỉ bộ nhớ."*

### Slide 15 — Mục III.4–III.5 (Pattern 2/3): Template Method Pattern
- **Ý tưởng & Bám sát PDF:** Nâng cấp `diag_slide13_template_method.png` thành `diag_v2_template_method.png`, chỉ ra rõ 2 cây Template (`BaseCharacter` → 3 Heroes; `EnemyBase/BossBase` → Creeps/Elites/Bosses) kèm giải pháp **hóa giải đánh đổi (`W`) kế thừa cứng** bằng cách tách `DamageCalculator` và ủy quyền `CreateDefaultStrategy()` sang `IAIStrategy`.
- **Viết tắt:** `FSM`, `DRY`, `W`, `SFX`.
- **Nói nhanh khi Demo:** *"Template Method giữ khung FSM và luồng nhận sát thương bất biến ở lớp cha, ủy quyền 6 chiêu thức cho lớp con và đã kết hợp thêm IAIStrategy để giải quyết nhược điểm cứng của kế thừa tĩnh."*

### Slide 16 — Mục III.4–III.5 (Pattern 3/3): Strategy, Factory, Decorator & Live OCP (PDF Tr.20)
- **Ý tưởng & Bám sát PDF:** Nâng cấp `diag_slide14_gof_roadmap.png` thành `diag_v2_gof_live_ocp.png` (từ kế hoạch thành **kết quả đã cài hoàn chỉnh**). Bên trái đối chiếu Code Smell cũ đã xóa; bên phải vẽ UML 3 mẫu Strategy–Factory–Decorator và kịch bản **Live OCP** sẵn sàng mở rộng trực tiếp khi bảo vệ (`SniperAmbushStrategy`, `CriticalSurgeDecorator`).
- **Viết tắt:** `GoF`, `OCP`, `DIP`, `Live OCP`, `W`.
- **Nói nhanh khi Demo:** *"Đây là bằng chứng đạt tiêu chí Live OCP: muốn thêm 1 AI mới hay 1 Buff Decorator mới, TV1 và TV2 chỉ cần tạo lớp mới kế thừa interface và đăng ký vào Registry, sửa 0 dòng lớp cũ và chạy lại 87 CoreUnit Tests xanh ngay trong dưới 2 giây."*

### Slide 17 — Mục III.6–III.7: Luồng Màn hình, Điều khiển & Tài nguyên Game (PDF Tr.21–22)
- **Ý tưởng & Bám sát PDF:** Tách riêng Mục III.6–III.7 ra 1 slide rộng thoáng (thay vì gộp 3 mục như slide 15 cũ): nửa trên vẽ **Scene Flow** (`MainMenu → Mode/Shop → Char/Stage → Battle → Pause/Settings → Victory/Defeat`), nửa dưới trình bày đúng 3 cột PDF Tr.22 (`[1. VIEW] Glass HUD`, `[2. INPUT] IInputProvider + 12 phím`, `[3. ASSETS] 56 .ogg Vorbis + 529 PNG`).
- **Viết tắt:** `UI/HUD`, `DIP`, `BGM/SFX`, `.ogg`, `PNG`, `SDF`.
- **Nói nhanh khi Demo:** *"Giao diện dùng thống nhất phong cách Glassmorphism, tách rời View và Logic; đầu vào trừu tượng qua IInputProvider cho phép rebind 12 phím ở SettingsModalUI; toàn bộ 56 file âm thanh .ogg được tối ưu tự động qua AudioImportPostprocessor."*

### Slide 18 — Mục III.8: Thiết kế Dữ liệu Màn chơi & Lưu/Tải Save/Load JSON (PDF Tr.23)
- **Ý tưởng & Bám sát PDF:** Trích nguyên văn cấu trúc `stickman_accounts.json`, `SettingsDataDTO`, và `GameStateDTO.cs` (`Active Enemies`, `Inventory`, `Buffs`, `Validate()`) kết hợp bảng minh bạch: `32 SO + JSON Auth + Settings` chạy trên active branch, còn `MidMatchSaveService` + `HighScoreRanker` + `game_balance.json` đã có trên nhánh TV2 (chờ merge `main`).
- **Viết tắt:** `JSON`, `DTO`, `SO`, `SHA-256`, `BXH`.
- **Nói nhanh khi Demo:** *"Dữ liệu cân bằng game tách ra 32 ScriptableObject và không bị Endless làm biến đổi gốc. Giao kèo lưu trận GameStateDTO đã đặt sẵn hàm Validate() ném SaveCorruptedException nếu dữ liệu bị sửa hỏng."*

### Slide 19 — Mục IV.1: Kiến trúc 3 Tầng Tách Logic CorePure – View – Input (PDF Tr.24–25)
- **Ý tưởng & Bám sát PDF:** Chiếu sơ đồ `diag_clean_architecture.png` nhấn mạnh bước nhảy lớn từ `19/11` (`89/92` file dính `UnityEngine`) sang `25/11` (**`60/60` file `Stickman.CorePure` đạt `0 using UnityEngine`** được khóa cứng bởi `Stickman.CorePure.asmdef`) kèm đánh đổi (`W`) về số lượng Adapter/DTO.
- **Viết tắt:** `Asmdef`, `ISP`, `DIP`, `DTO`, `W`.
- **Nói nhanh khi Demo:** *"Cải tiến kiến trúc quan trọng nhất của nhóm là tách trọn 60 file vào Assembly Stickman.CorePure với cờ noEngineReferences = true. Nhờ vậy nếu gỡ bỏ lớp Unity View, lõi game vẫn biên dịch và pass 87 Unit Test độc lập."*

### Slide 20 — Mục IV.2: 4 Nguyên lý OOP & 5 Nguyên lý SOLID trong Mã nguồn (PDF Tr.26)
- **Ý tưởng & Bám sát PDF:** Lưới 4 ô bám sát đúng 4 tiêu chí `#13–#16` của PDF Tr.26: chỉ rõ `SerializeField`/Clamp bất biến (`#13`), xóa chuỗi `is/as` bằng **`ICombatTargetProfile`** & **`IFreezable`** chuẩn LSP (`#14`), 7 Interface ISP (`#15`), DIP Constructor Injection (`#16`), đồng thời ghi nhận trung thực vẫn còn `UIManager`/`TrainingModeManager` lớn ở tầng View.
- **Viết tắt:** `OOP`, `SOLID`, `LSP`, `SRP`, `ISP`, `OCP`, `DIP`, `DI`.
- **Nói nhanh khi Demo:** *"Trong lần nâng cấp vừa qua, nhóm đã loại bỏ chuỗi ép kiểu is/as cũ bằng interface ICombatTargetProfile và IFreezable để tuân thủ LSP, tách IDamageable thành 7 Interface gọn theo ISP và tiêm phụ thuộc trong CorePure."*

### Slide 21 — Mục IV.3: Hiệu năng (`Object Pool`) & 5 Custom Exceptions (PDF Tr.27)
- **Ý tưởng & Bám sát PDF:** Kết hợp tối ưu thời gian thực (`deltaTime`, `FixedUpdate`, `CombatObjectPool` 96/24/32/32, `DamagePopupManager` 36, `HitSparkManager` 20, `AudioImportPostprocessor` Vorbis) với bảng **5 Custom Exceptions** thuần C# gốc `StickmanGameException` kèm đoạn code `ValidatePurchaseOrThrow` chứng minh **0 catch nuốt lỗi**.
- **Viết tắt:** `FPS`, `GC`, `O(1)`, `RAM`, `BVA`.
- **Nói nhanh khi Demo:** *"Để giữ ổn định 60 FPS lúc wave đông, nhóm cài Generic ObjectPool<T> tái sử dụng đạn, tia năng lượng, vụ nổ và quái kèm pool VFX; về an toàn lỗi, 5 Custom Exception thuần C# chặn mọi trạng thái sai ở cả Combat, Shop và Save."*

### Slide 22 — Mục IV.4–IV.5: Tổ chức Solution/Project & Naming Convention (PDF Tr.28–29)
- **Ý tưởng & Bám sát PDF:** Nâng cấp trực tiếp từ Slide 17 cũ: bên trái vẽ **cây thư mục thực tế chuẩn sạch** của `Stickman game/` (`CorePure/`, `Scripts/`, `Editor/`, `Resources/Audio/`, `Tests/`, `Tools/`, `docs/`, `.gitignore`, `README.md`); bên phải đối chiếu **6 quy chuẩn đặt tên C#/Unity** cùng output `verify_project.py` (`Roslyn -warn:4 -warnaserror+ = 0 cảnh báo`, `0` lỗi lệch `Class=Filename`).
- **Viết tắt:** `Asmdef`, `Roslyn`, `DTO`, `SO`.
- **Nói nhanh khi Demo:** *"Kho mã được tổ chức chuẩn Unity + Assembly CorePure sạch rác nhờ .gitignore và script verify_project.py ép Roslyn coi mọi cảnh báo là lỗi trên toàn bộ 172 file C#."*

### Slide 23 — Mục V.1: Kiểm thử Logic 4 Lớp (`256/256 PASS`) & Test Doubles (PDF Tr.30)
- **Ý tưởng & Bám sát PDF:** Trình bày bảng 4 tầng kiểm thử (`CoreUnit TV1: 54`, `CoreUnit TV2: 33`, `EditMode Integration: 61`, `PlayMode E2E: 108` → **`256/256 PASS`, `0` Fail, `0` Ignore**), giới thiệu 4 Test Doubles (`MockStatSource`, `StubInputProvider`, `SpyAudioService`, `InMemorySaveStorage`) và kỹ thuật `EP/BVA/Fault-Injection`.
- **Viết tắt:** `EP`, `BVA`, `E2E`, `PASS`, `F11`.
- **Nói nhanh khi Demo:** *"Tất cả 256 bài test ở 4 tầng đều chạy xanh 100%, trong đó 87 CoreUnit Tests chạy không cần Scene trong dưới 1 giây với Mock và Stub cô lập TV1–TV2."*

### Slide 24 — Mục V.2: Quy trình Git Nhóm (`42 Commits`) & Pipeline Clean-Room Build (PDF Tr.30–31)
- **Ý tưởng & Bám sát PDF:** Làm rõ cải tiến so với mốc 19/11 (*chỉ có 1 commit & nhét sẵn bản `.exe` vào repo*): hiện có **`42` commits trên nhiều nhánh** (`TV1: 27`, `TV2: 15`) và quy trình **1 lệnh `Tools\build_cleanroom.ps1`** chạy `verify_project.py` → `148` EditMode Tests → Build Win64 ra ngoài thư mục Git (`..\BuildOutput\`).
- **Viết tắt:** `PR`, `CLI`, `Win64`, `LOC`.
- **Nói nhanh khi Demo:** *"Thực hiện đúng yêu cầu không để bản Release đóng sẵn trong Git, nhóm viết công cụ CleanRoomBuildTool xuất file chạy Win64 ra ngoài thư mục repo chỉ bằng 1 lệnh PowerShell tự kiểm tra sạch từ Roslyn đến Unit Test."*

### Slide 25 — Tự đánh giá Checklist MI4090 (1/3): Tổng quan Tiến độ (`4.50 → 8.625 → 8.5 / A`)
- **Ý tưởng & Bám sát PDF:** Trình bày trực quan biểu đồ `diag_eval_progress.png` đối chiếu 5 nhóm Rubric giữa `19/11` (`4.50đ — Loại D`) và `25/11` (**`8.625đ → chốt 8.5 / 10 — Xếp loại A`**), khẳng định **2 cổng kiểm định `PASS`**, đạt `19/20` check và minh bạch tự chấm `C` ở tiêu chí `4.2` do chủ động lược bỏ Mục III.3.
- **Viết tắt:** `PASS`, `HUST`, `FSM`, `WARN_DEEP`.
- **Nói nhanh khi Demo:** *"So với bảng tự đánh giá đầu tiên ngày 19/11 là 4.5 điểm, nhóm đã khắc phục hết các cổng chặn về Pure Core, Audio, GoF và Test để đạt 8.625 điểm thực tính, làm tròn 8.5 loại A theo đúng file Excel."*

### Slide 26 — Tự đánh giá Checklist MI4090 (2/3): Chi tiết Trục I (`3.500 / 4.000đ`)
- **Ý tưởng & Bám sát PDF:** Tách riêng 8 dòng tiêu chí `1.1–2.4` ra 1 slide chữ rõ nét, khớp 100% file Excel `Checklist_BTL_Game_v2026_TuDanhGia.xlsx`: 4 điểm `A` (`1.1`, `1.3`, `2.1`, `2.2`) và 4 điểm `B` (`1.2`, `1.4`, `2.3`, `2.4`) kèm minh chứng file/chỉ số thật.
- **Viết tắt:** `PCU`, `UC`, `SO`, `SHA-256`, `BXH`, `VFX`.
- **Nói nhanh khi Demo:** *"Trục I hoàn thiện sản phẩm đạt 3.5/4 điểm với 4 tiêu chí xuất sắc về quy mô 14 PCU, chiều sâu AI/Item, hệ thống 56 Audio và ổn định không crash."*

### Slide 27 — Tự đánh giá Checklist MI4090 (3/3): Chi tiết Trục II (`5.125 / 6.000đ`)
- **Ý tưởng & Bám sát PDF:** Tách riêng 12 dòng tiêu chí `3.1–5.3` ra 1 slide riêng, khớp 100% file Excel (6 điểm `A`, 5 điểm `B`, 1 điểm `C` tại `4.2` do bỏ III.3), kèm thẻ vàng chốt **3 việc làm nốt trước chung kết** (hợp nhất nhánh Save/PR #6, lập biên bản Playtest 15 ca + video demo, tách nhỏ `UIManager.cs`).
- **Viết tắt:** `A ↔ B`, `O(·)`, `LSP`, `SOLID`, `Live OCP`, `EP`, `BVA`.
- **Nói nhanh khi Demo:** *"Trục II hiểu sâu đạt 5.125/6 điểm; nhóm cũng liệt kê rõ 3 việc cuối cùng gồm merge nốt nhánh Save giữa trận của TV2, viết biên bản Playtest chéo và quay video 3–5 phút trước khi bảo vệ chính thức."*

### Slide 28 — Tổng kết Demo & Sẵn sàng Thao tác Trực tiếp / Q&A (PDF Tr.32)
- **Ý tưởng & Bám sát PDF:** Trang kết thúc chuẩn Demo gồm 4 thẻ trình diễn thực tế tại chỗ (*Gameplay + Audio/Keybinds*; *CorePure `0%` Unity + `256` Tests*; *Clean-Room Build 1 lệnh*; *Live OCP & Vấn đáp `A ↔ B`*).
- **Viết tắt:** `PCU`, `Win64`, `PASS`, `Live OCP`, `Q&A`.
- **Nói nhanh khi Demo:** *"Phần báo cáo slide của nhóm xin tạm dừng ở đây. Sau đây nhóm xin phép chạy trực tiếp bản build Clean-Room của MULTI-DIMENSIONS STICKMAN và sẵn sàng trả lời câu hỏi cũng như thực hiện mở rộng Live OCP theo yêu cầu của thầy cô."*
