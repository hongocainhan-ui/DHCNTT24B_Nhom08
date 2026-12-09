# UniLib – Hệ thống quản lý thư viện (Nhóm 8 – DHCNTT24B)

[![CI](https://github.com/hongocainhan-ui/DHCNTT24B_Nhom08/actions/workflows/ci.yml/badge.svg)](https://github.com/hongocainhan-ui/DHCNTT24B_Nhom08/actions/workflows/ci.yml)

Repo chung của nhóm, gồm:

| Thư mục     | Nội dung                                                         |
|-------------|------------------------------------------------------------------|
| `backend/`  | Web API ASP.NET Core (.NET 10), PostgreSQL, EF Core, Hangfire    |
| `frontend/` | Giao diện React + Vite (chưa có, sẽ bổ sung)                     |
| `Huong Doi Tuong/` | Tài liệu: phân công, spec thống nhất, báo cáo              |

## Cấu trúc backend

```
backend/
├── UniLib.sln
├── src/
│   ├── UniLib.Domain/          Entity, enum, lỗi nghiệp vụ (không phụ thuộc gì)
│   ├── UniLib.Application/     Use case (command/query), validation, interface
│   ├── UniLib.Infrastructure/  EF Core + PostgreSQL, migration, seed, Hangfire job
│   └── UniLib.WebAPI/          Controller, cấu hình, Program.cs
└── tests/
    ├── UniLib.Domain.Tests/
    └── UniLib.WebAPI.Tests/
```

Thêm chức năng mới thì đi theo thứ tự: **Domain → Application → Infrastructure → WebAPI**.

---

## 1. Cài đặt (làm 1 lần)

Cần có:

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0): kiểm tra bằng `dotnet --version`
- [PostgreSQL](https://www.postgresql.org/download/) (chạy ở `localhost:5432`, nhớ mật khẩu user `postgres` lúc cài)
- Git và một IDE: Visual Studio 2022+, Rider hoặc VS Code (kèm C# Dev Kit)

Tải repo về:

```powershell
git clone https://github.com/hongocainhan-ui/DHCNTT24B_Nhom08.git
cd DHCNTT24B_Nhom08/backend
```

Cài công cụ `dotnet-ef` (đã khai báo sẵn trong `backend/dotnet-tools.json`):

```powershell
dotnet tool restore
```

## 2. Khai báo mật khẩu CSDL trên máy mình

`appsettings.json` **không chứa mật khẩu**. Mỗi người tự đặt chuỗi kết nối bằng *user-secrets*.
Cách này chỉ lưu trên máy bạn, không bị đưa lên GitHub:

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=unilib;Username=postgres;Password=MAT_KHAU_CUA_BAN" --project src/UniLib.WebAPI
```

> Không cần tự tạo database `unilib`: lần chạy đầu, API tự tạo bảng và nạp dữ liệu mẫu.
> ⚠️ Đừng ghi mật khẩu vào `appsettings.json` rồi commit.

## 3. Chạy API

```powershell
dotnet run --project src/UniLib.WebAPI
```

Khi chạy ở môi trường Development, API sẽ tự **áp dụng migration** và **nạp dữ liệu mẫu** nếu CSDL còn trống.

| Địa chỉ                                | Dùng để                                   |
|----------------------------------------|-------------------------------------------|
| http://localhost:5058/swagger          | Xem và thử các API                        |
| http://localhost:5058/openapi/v1.json  | File mô tả API (cho frontend)             |
| http://localhost:5058/hangfire         | Theo dõi các job chạy ngầm                |
| http://localhost:5058/api/v1/dev/clock | Xem / chỉnh ngày giả lập để demo trả trễ  |

Frontend (Vite) chạy ở `http://localhost:5173` đã được cho phép CORS sẵn.

### Tài khoản mẫu (chỉ dùng khi chạy trên máy)

| Vai trò       | Email                            | Mật khẩu     |
|---------------|----------------------------------|--------------|
| Quản trị viên | `admin@unilib.local`             | `Admin@123`  |
| Thủ thư       | `thuthu1@unilib.local`, `thuthu2@unilib.local` | `Thuthu@123` |
| Bạn đọc       | `sv001@unilib.local` … `sv006@unilib.local`, `gv001@unilib.local` | `Docgia@123` |

Mỗi bạn đọc mẫu ứng với một tình huống demo (thẻ hết hạn, bị khóa, đang quá hạn, còn nợ phạt…).
Chi tiết xem ghi chú đầu file `src/UniLib.Infrastructure/Persistence/Seed/DbSeeder.cs`.

Muốn **xoá sạch dữ liệu và nạp lại từ đầu**:

```powershell
dotnet ef database drop --force --project src/UniLib.Infrastructure --startup-project src/UniLib.WebAPI
```

Sau đó chạy lại API.

## 4. Chạy test

```powershell
dotnet test
```

Chạy trong thư mục `backend/`. Nên chạy trước mỗi lần push.

> Nếu báo lỗi *"file is locked by .NET Host"* thì API đang chạy (hoặc đang debug). Hãy tắt API rồi chạy lại test.

## 5. Khi sửa entity (thêm/đổi bảng, cột)

Tạo migration mới, đặt tên mô tả thay đổi:

```powershell
dotnet ef migrations add TenThayDoi --project src/UniLib.Infrastructure --startup-project src/UniLib.WebAPI
```

Lần chạy API tiếp theo sẽ tự cập nhật CSDL.
Hai người **không nên cùng tạo migration một lúc**: báo nhóm trước, và luôn `git pull` để lấy migration mới nhất trước khi tạo.

---

## Quy trình làm việc nhóm với Git

1. Cập nhật `main` mới nhất:
   ```powershell
   git checkout main
   git pull
   ```
2. Tạo nhánh riêng cho việc mình làm:
   ```powershell
   git checkout -b feature/ten-chuc-nang
   ```
   Tên nhánh: `feature/...` (chức năng), `fix/...` (sửa lỗi), `docs/...` (tài liệu).
3. Code, chạy `dotnet test`, rồi commit:
   ```powershell
   git add .
   git commit -m "feat(muon-tra): them API lap phieu muon"
   ```
   Tiền tố commit: `feat`, `fix`, `docs`, `test`, `refactor`, `chore`.
4. Đẩy lên GitHub:
   ```powershell
   git push -u origin feature/ten-chuc-nang
   ```
5. Lên GitHub mở **Pull Request** vào `main`. Nhờ một bạn xem lại, ổn thì **Merge**.

Quy tắc chung:

- **Không** push thẳng lên `main`.
- Chia việc theo khu vực để hai người không sửa cùng một file.
- Commit nhỏ, push thường xuyên. Pull `main` mỗi khi bắt đầu việc mới.
- Không commit `bin/`, `obj/`, `.vs/`, `node_modules/`, file `.env` hay mật khẩu (đã có `.gitignore`).
- Tài liệu Word viết chung trên Google Docs, chỉ đưa bản cuối vào `Huong Doi Tuong/`.
