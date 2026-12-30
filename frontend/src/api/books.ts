import { apiClient } from "./client"

/**
 * Hợp đồng dữ liệu với backend R3 (nhánh feature/books-catalog).
 * Các kiểu bên dưới dùng PascalCase, nhưng ASP.NET Core trả JSON camelCase, nên mọi response
 * đi qua `toPascal` trước khi tới trang. Khi cả nhóm thống nhất đổi kiểu sang camelCase thì bỏ hàm này.
 */

export interface PagedResult<T> {
  Items: T[]
  Page: number
  PageSize: number
  TotalItems: number
  TotalPages: number
}

export interface BookListItemDto {
  Id: string
  Code: string
  Title: string
  Isbn?: string | null
  CategoryName: string
  PublishYear?: number | null
  CoverPrice: number
  CoverUrl?: string | null
  AvailableQty: number
  BorrowedQty: number
}

export interface CategoryDto {
  Id: string
  Name: string
  Description?: string | null
}

export interface CopyDto {
  Id: string
  Barcode: string
  Status: string
  Condition: string
  ShelfCode?: string | null
}

export interface BookDetailDto {
  Id: string
  Code: string
  Title: string
  Isbn?: string | null
  CategoryName: string
  PublisherName?: string | null
  AuthorNames: string[]
  PublishYear?: number | null
  PageCount?: number | null
  CoverPrice: number
  CoverUrl?: string | null
  Description?: string | null
  Copies: CopyDto[]
}

export interface BookListParams {
  q?: string
  categoryId?: string
  available?: boolean
  sort?: string
  page?: number
  pageSize?: number
}

function clean(params: object) {
  return Object.fromEntries(
    Object.entries(params).filter(([, value]) => value !== undefined && value !== ""),
  )
}

/** Đổi tên trường camelCase → PascalCase (đệ quy) cho khớp các interface ở trên. */
function toPascal<T>(value: unknown): T {
  if (Array.isArray(value)) return value.map((v) => toPascal(v)) as T
  if (value === null || typeof value !== "object") return value as T
  return Object.fromEntries(
    Object.entries(value).map(([key, v]) => [key.charAt(0).toUpperCase() + key.slice(1), toPascal(v)]),
  ) as T
}

export const bookApi = {
  /** GET /books — danh sách tìm kiếm, gợi ý; dùng chung cho trang chủ và trang tìm kiếm. */
  list(params: BookListParams = {}) {
    return apiClient
      .get<unknown>("/books", { params: clean(params) })
      .then((r) => toPascal<PagedResult<BookListItemDto>>(r.data))
  },

  /** GET /categories — thể loại đổ vào ô lọc trang tìm kiếm và form quản trị. */
  categories() {
    return apiClient
      .get<unknown>("/categories")
      .then((r) => toPascal<CategoryDto[]>(r.data))
  },

  /** GET /books/{id} — chi tiết đầu sách kèm danh sách bản sao; 404 nếu không có. */
  getById(id: string) {
    return apiClient
      .get<unknown>(`/books/${id}`)
      .then((r) => toPascal<BookDetailDto>(r.data))
  },
}
