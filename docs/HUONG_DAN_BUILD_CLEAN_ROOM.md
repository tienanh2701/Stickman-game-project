# Hướng dẫn Build & Kiểm chứng Clean-Room (MI4090)

Tài liệu này mô tả quy trình **Clean-Room Build** chuẩn cho dự án **MULTI-DIMENSIONS STICKMAN** (Unity `6000.5.4f1`, `.NET Standard 2.1`, Standalone Windows 64-bit).

> **Nguyên tắc Clean-Room (Tiêu chí 1.4 – Giảng viên MI4090):**
> Repository Git **KHÔNG chứa thư mục `Releases/` hay file `.exe` build sẵn**. Người chấm (hoặc CI) kéo mã nguồn sạch từ GitHub, chạy kiểm thử và biên dịch ra thư mục nằm **bên ngoài** thư mục Unity project (mặc định `../BuildOutput/MULTI-DIMENSIONS_STICKMAN_Win64/`). Test `Tier1_AssetAndHygieneTests.F11_T1` trực tiếp khóa lỗi nếu có `Releases/` hoặc `__pycache__/` trong mã nguồn.

---

## 1. Yêu cầu môi trường (Clean Machine Prerequisites)

| Thành phần | Phiên bản / Yêu cầu tối thiểu |
|---|---|
| Hệ điều hành | Windows 10 / 11 (64-bit) |
| Unity Editor | **Unity 6 (`6000.5.4f1`)** kèm module **Windows Build Support (IL2CPP / Mono)** |
| Git | Git `>= 2.40` (`git clone` từ repo sạch) |
| PowerShell | Windows PowerShell 5.1 hoặc PowerShell 7+ |
| Python (tùy chọn Static Check) | Python 3.10+ (luôn chạy kèm cờ `-B` để không sinh `__pycache__/`) |

---

## 2. Cấu trúc Pipeline Clean-Room trong Repo

- [`Assets/Editor/CleanRoomBuildTool.cs`](../Assets/Editor/CleanRoomBuildTool.cs): Công cụ Unity Editor (`StickmanBeatEmUp.EditorTools.CleanRoomBuildTool`) cung cấp cả menu Unity và entrypoint dòng lệnh `-executeMethod`. Có lớp bảo vệ chặn mọi đường dẫn output nằm bên trong `Stickman game/`.
- [`Tools/build_cleanroom.ps1`](../Tools/build_cleanroom.ps1): Script PowerShell tự động tìm Unity CLI/Editor, chạy cổng kiểm thử (EditMode & tùy chọn PlayMode), xóa sạch output cũ ngoài repo, gọi `BuildWindows64` và xác minh file `.exe` + thư mục `_Data`.
- **3 Scene chính thức** trong `EditorBuildSettings`:
  1. `Assets/Scenes/MainMenu.unity`
  2. `Assets/Scenes/Stickman_DemoScene.unity`
  3. `Assets/Scenes/CharacterSelectScene.unity`

---

## 3. Quy trình Build Clean-Room (3 Bước từ máy trắng)

### Bước 1: Clone mã nguồn sạch từ GitHub

```powershell
git clone https://github.com/tienanh2701/Stickman-game-project.git
cd "Stickman-game-project\Stickman game"
```

### Bước 2: Kiểm tra tĩnh & Chạy Unit/Integration Tests (tùy chọn nhưng khuyến nghị)

```powershell
# (Tùy chọn) Kiểm tra Roslyn compile & hygiene Clean-Room (cờ -B không tạo __pycache__)
python -B Tools\verify_project.py

# Chạy toàn bộ Clean-Room pipeline: EditMode Gate -> Build Standalone Win64
powershell -ExecutionPolicy Bypass -File Tools\build_cleanroom.ps1
```

Các tùy chọn mở rộng của `Tools\build_cleanroom.ps1`:

```powershell
# Bỏ qua bước chạy Test để build nhanh khi đã test trước đó:
powershell -ExecutionPolicy Bypass -File Tools\build_cleanroom.ps1 -SkipTests

# Chạy cả EditMode + PlayMode trước khi build:
powershell -ExecutionPolicy Bypass -File Tools\build_cleanroom.ps1 -IncludePlayModeTests

# Chỉ định thư mục xuất build tùy chỉnh (bắt buộc nằm ngoài Stickman game/):
powershell -ExecutionPolicy Bypass -File Tools\build_cleanroom.ps1 -OutputDir "D:\CleanBuild\Stickman"
```

### Bước 3: Hoặc Build trực tiếp từ Unity Editor GUI

1. Mở Unity Hub -> Add project from disk -> chọn thư mục `Stickman game`.
2. Trên thanh menu Unity Editor, chọn:
   **`Tools -> Stickman -> Build Windows 64-bit (Clean-Room)`**
3. Sản phẩm tự động xuất ra:
   `..\BuildOutput\MULTI-DIMENSIONS_STICKMAN_Win64\MULTI-DIMENSIONS STICKMAN.exe`

---

## 4. Chạy và Kiểm thử bản Build Clean-Room

Sau khi build xong:

```powershell
& "..\BuildOutput\MULTI-DIMENSIONS_STICKMAN_Win64\MULTI-DIMENSIONS STICKMAN.exe"
```

### Checklist kiểm tra sau build (~2–3 phút):
- [ ] Game mở vào `MainMenu`, có nhạc nền và hiệu ứng âm nút bấm UI.
- [ ] Vào **Cài đặt (Settings)**: kéo thanh `Master / BGM / SFX` thấy âm lượng đổi ngay; đổi phím kỹ năng (Rebind) từ chối phím trùng với thông báo lỗi rõ ràng.
- [ ] Vào **Character Select**: chuyển đổi giữa `Goku`, `Eren`, `Diend` phát đúng SFX đặc trưng.
- [ ] Vào **Campaign / Endless / Training**: `WASD` di chuyển, `J/K/L/U/I/O` đánh & tung chiêu, biến hình (`SSJ`, `Titan`, `Kiva`), tiêu thụ vật phẩm, `ESC` tạm dừng và thoát sạch không báo lỗi trong `Player.log`.
- [ ] Kiểm tra lại `git status` trong thư mục `Stickman game/`: **0** file build rác, **0** `Releases/`, **0** `__pycache__/`.
