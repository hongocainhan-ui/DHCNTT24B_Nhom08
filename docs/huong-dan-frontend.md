# Hướng dẫn Frontend UniLib — dùng chung cho nhóm (phần Diễm My dựng nền)

Tài liệu này tóm tắt phần nền Frontend đã có trong `frontend/src/`: cách chạy, gọi API, phân quyền route, component dùng chung và quy trình Git. Người làm trang sau (Ái Nhân, Kim Ngân) chỉ cần import lại, không dựng lại từ đầu.

## 1. Chạy dự án

Yêu cầu: Node.js 20+, .NET 10 SDK, PostgreSQL chạy cổng 5432 (database `unilib`).

```powershell
# Backend (cổng 5058, Swagger: http://localhost:5058/swagger)
dotnet run --project backend/src/UniLib.WebAPI

# Frontend (một cửa sổ terminal khác)
cd frontend
npm install
npm run dev      # http://localhost:5173
npm run lint     # kiểm tra style
npm run build    # build production (tsc -b && vite build)
```

Trước khi gọi API từ FE, tạo `frontend/.env` (tham khảo `.env.example`):

```
VITE_API_URL=http://localhost:5058/api/v1
```

## 2. `src/api/client.ts` — axiosClient dùng chung

- `apiClient`: axios instance gắn `baseURL` = `VITE_API_URL` (mặc định `http://localhost:5058/api/v1`), timeout 15s, header JSON.
- Interceptor request: tự gắn `Authorization: Bearer <token>` từ `localStorage` với key `unilib.token`.
- Interceptor response: lỗi 401 sẽ xóa phiên và đưa về `/login`; đã dựng sẵn khối **silent refresh** (`tryRefresh`) gọi `POST /auth/refresh` — endpoint này do phần R6 (đăng nhập/thẻ QR) cung cấp sau, khi có thật chỉ cần chỉnh URL và tên field trong `tryRefresh()`, không sửa chỗ gọi.
- `ApiError`: chuẩn hóa lỗi có `status`, `code` (BR-xx), `message` để trang FE hiển thị bằng toast (`sonner` đã gắn `Toaster` trong `main.tsx`).

Key trong `localStorage`:

| Key | Ý nghĩa |
|---|---|
| `unilib.token` | Access token Bearer |
| `unilib.refreshToken` | Refresh token (chờ R6 cấp) |
| `unilib.role` | Vai trò: `Reader` / `Librarian` / `Admin` |

Gọi API mẫu (xem `src/api/books.ts`):

```ts
import { apiClient } from "@/api/client"

export const bookApi = {
  list(params: BookListParams = {}) {
    return apiClient.get<PagedResult<BookListItemDto>>("/books", { params: clean(params) })
      .then((r) => r.data)
  },
}
```

## 3. Route phân quyền — `src/routes/guards.tsx`

`App.tsx` chia 3 nhóm qua các guard:

| Guard | Áp cho | Điều kiện cho qua |
|---|---|---|
| `PublicRoute` | `/`, `/books`, `/login` | Không chặn |
| `ReaderRoute` | `/my/card`, `/my/loans`, `/my/fines` | Có `unilib.token` |
| `StaffRoute` | `/desk/*`, `/admin/*` | Có token và role `Librarian` hoặc `Admin` |

Khi trang đăng nhập (R6) xong, sau khi nhận token chỉ cần:

```ts
localStorage.setItem("unilib.token", accessToken)
localStorage.setItem("unilib.role", role)
```

là các guard hoạt động; không cần sửa `guards.tsx`.

## 4. Component dùng chung — `src/components/shared/`

| Component | Dùng cho | Props |
|---|---|---|
| `BookCard` | Thẻ sách ở trang chủ và trang tìm kiếm; bấm vào điều hướng `/books/:id` | `{ book: BookListItemDto }` |
| `StatusBadge` | Nhãn trạng thái bản sao (`Available / OnHold / Borrowed / Withdrawn`), tự lấy màu từ `lib/status-styles.ts` | `{ value: string; className? }` |
| `Pagination` | Điều hướng trước/sau cho mọi danh sách phân trang; ẩn khi `totalPages <= 1` | `{ page, totalPages, onPageChange }` |
| `HoldingMeter` | Thước "Đang giữ x/5 cuốn" (BR-21: tối đa 5 cuốn/bạn đọc) | `{ holding, max = 5 }` |

Phần mượn / trả / phạt (Ái Nhân) thêm:

| Component | Dùng cho |
|---|---|
| `ScanInput` | Ô quét mã ở quầy (máy quét cầm tay hoặc nhập tay). Có sẵn prop `camera` để gắn `QrScanner` webcam |
| `DataState` | Khung đang tải / lỗi / rỗng cho danh sách |
| `Tabs` | Nhóm nút chuyển tab |
| `LoanItemBadge`, `LoanStatusBadge` | Nhãn của một cuốn / của cả phiếu mượn |

**Đăng nhập thử (tạm):** khi chạy `npm run dev`, trang `/login` cho chọn tài khoản mẫu (`TT001`, `SV001`…) qua header `X-Dev-User`. Khi có trang đăng nhập thật thì xóa `features/auth/DevLogin.tsx` và phần `DEV_USER_KEY` trong `api/client.ts`.

**Kiểu JSON:** backend trả camelCase. `api/circulation.ts` khai báo camelCase; `api/books.ts` còn PascalCase nên đi qua `toPascal`.

Khung trạng thái dữ liệu: trang dùng `useQuery` của TanStack Query và tự render 3 trạng thái `isLoading` (skeleton), `isError` (nút Thử lại), rỗng (danh sách 0) theo mẫu trong `features/catalog/HomePage.tsx`.

## 5. API R3 đã có (nhánh `feature/books-catalog`)

| Method | Endpoint | Dùng cho |
|---|---|---|
| GET | `/books?q=&categoryId=&available=&sort=&page=&pageSize=` | Danh sách sách, tìm/lọc/sắp xếp/phân trang |
| GET | `/books/{id}` | Chi tiết đầu sách + danh sách bản sao (barcode, trạng thái, tình trạng, kệ) |
| GET | `/categories` · `/authors` · `/publishers` · `/shelves` | Nạp danh mục cho ô lọc và form nhập sách |

Backend theo kiến trúc CQRS: Controller mỏng → Query/Command qua MediatR → Handler dùng `IApplicationDbContext` (EF Core) → PostgreSQL; truy vấn đọc dùng `AsNoTracking()`.

## 6. Quy trình Git của nhóm

1. Đảm bảo `main` mới nhất: `git switch main; git pull origin main`.
2. Tạo nhánh theo chức năng: `git switch -c feature/<việc>` (ví dụ `feature/book-copies`).
3. Commit theo Conventional Commits, thể mệnh lệnh, tiếng Anh: `feat(books): ...`, `fix(ui): ...`, `docs: ...`.
4. Push: `git push -u origin feature/<việc>`.
5. Mở Pull Request: base `main` ← compare nhánh việc; ghi What / Why / How to test; để **ít nhất 1 bạn khác review** rồi Merge.
6. Sau khi Merge: `git switch main; git pull origin main`; việc mới tạo nhánh mới.
7. Không commit thẳng `main`; không thêm `node_modules/`, `bin/`, `obj/`, `.env` (đã có `.gitignore`).

### Các nhánh PR đang chờ (cập nhật 14/12)

| Nhánh | Nội dung | So sánh |
|---|---|---|
| `feature/frontend-setup` | Khung FE, 2 layout, badge màu | `compare/main...feature/frontend-setup` |
| `feature/books-catalog` | API sách + danh mục (BE R3) | `compare/main...feature/books-catalog` |
| `feature/catalog-frontend` | axiosClient, guards, component chung, trang chủ | `compare/main...feature/catalog-frontend` |

## 7. Tiến độ & lịch 10 ngày của Diễm My (14→23/12)

Ký hiệu: FE = Frontend, BE = Backend, PTPM = báo cáo Phân tích thiết kế OOP; ✅ đã làm, ⏳ chưa làm.

| Ngày | Việc | Loại | Trạng thái |
|---|---|---|---|
| Đã có (08–13/12) | Khung React 19 + Vite + TS + Tailwind + shadcn/ui | FE | ✅ `8d2202e` |
| Đã có (12/12) | MainLayout + AdminLayout + route placeholder + badge màu | FE | ✅ `7d1d688` (chờ merge) |
| Đã có (13/12) | axiosClient + QueryProvider + toast + 3 guard phân quyền | FE | ✅ `ca40cb6` (chờ merge) |
| Đã có (13/12) | BookCard/StatusBadge/Pagination/HoldingMeter + `api/books.ts` + HomePage | FE | ✅ `6cca42c` (chờ merge) |
| Đã có (13/12) | GET `/books`, `/books/{id}`, `/categories/authors/publishers/shelves` | BE | ✅ `0ded47a` (chờ merge) |
| **14/12** | Merge 3 PR; file hướng dẫn này; khối silent-refresh cho 401; `lint` + `build` xanh | FE chung | 🟡 hướng dẫn + refresh ✅; PR merge ⏳; build ⏳ |
| **15/12** | Trang Tìm kiếm `/books` (lọc, phân trang, lưới `BookCard`, loading/rỗng/lỗi) | FE | ⏳ (API list đã có sẵn) |
| **16/12** | Trang Chi tiết `/books/:id` (danh sách bản sao, `HoldingMeter`) | FE | ⏳ (API detail đã có sẵn) |
| **17/12** | API bản sao: `GET /books/{id}/copies`, `PATCH /copies/{id}`, `GET /copies/{id}/history` | BE | ⏳ |
| **18/12** | `POST /stock-receipts`: phiếu nhập (transaction sinh bản sao + barcode, cập nhật đếm) và phiếu thanh lý (chặn bản đang mượn, ẩn mềm) | BE | ⏳ |
| **19/12** | Admin Quản lý bản sao `/admin/copies` (bảng, form sửa, tab lịch sử) | FE | ⏳ |
| **20/12** | `POST /copies/labels` (BE); Admin Phiếu nhập/thanh lý `/admin/stock`; `BarcodeLabel` JsBarcode Code128 in nhiều nhãn A4 (FE) | BE + FE | ⏳ |
| **21/12** | PTPM: đặc tả UC4, UC10, UC11, UC12, UC13; sơ đồ tuần tự phiếu nhập; sơ đồ trạng thái `BookCopy`; sơ đồ lớp `Book/BookCopy/Author/Category/Shelf` | PTPM | ⏳ |
| **22/12** | BE `POST/PUT/DELETE` ẩn mềm cho đầu sách và danh mục; FE `/admin/books`, `/admin/categories` | BE + FE | ⏳ |
| **23/12** | Giải thích pattern Repository, CQRS/Mediator, Chain of Responsibility, Factory Method; (Nên có) dashboard Recharts + `/reports/*`, tìm không dấu `unaccent + pg_trgm`; kiểm mobile; báo cáo môn Front end; tổng hợp PR + test xanh | PTPM + FE + BE | ⏳ |

Ưu tiên nếu thiếu thời gian: (1) nền Tuần 1 + trang công khai; (2) khối R3 bắt buộc ngày 17–20; (3) sơ đồ UML + pattern ngày 21–22; (4) hạng mục Nên có và báo cáo ngày 23.
