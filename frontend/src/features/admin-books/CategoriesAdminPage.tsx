import { useQuery } from "@tanstack/react-query"
import { bookApi } from "@/api/books"
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table"

/**
 * Admin: danh mục thể loại sách (R3, Day 6).
 * Đọc GET /categories; việc thêm/sửa danh mục sẽ bám sau khi backend có CRUD danh mục.
 */
export default function CategoriesAdminPage() {
  const categoriesQuery = useQuery({
    queryKey: ["admin-categories"],
    queryFn: () => bookApi.categories(),
  })

  const categories = categoriesQuery.data ?? []

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold text-slate-900">Danh mục thể loại</h1>
          <p className="mt-1 text-sm text-slate-600">
            Danh mục dùng cho ô lọc công khai và form nhập đầu sách.
          </p>
        </div>
        <div className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-xs text-amber-800">
          Hiện là danh sách đọc; thêm/sửa danh mục chờ API CRUD.
        </div>
      </div>

      {categoriesQuery.isLoading && (
        <div className="space-y-2">
          {Array.from({ length: 5 }).map((_, index) => (
            <div key={index} className="h-12 animate-pulse rounded-lg border border-slate-200 bg-slate-100" />
          ))}
        </div>
      )}

      {categoriesQuery.isError && !categoriesQuery.isLoading && (
        <div className="rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-700">
          Không tải được danh mục. Kiểm tra backend ở cổng 5058 rồi thử lại.
        </div>
      )}

      {!categoriesQuery.isLoading && !categoriesQuery.isError && categories.length === 0 && (
        <div className="rounded-xl border-dashed border-slate-300 bg-white p-8 text-center text-sm text-slate-500">
          Chưa có thể loại nào.
        </div>
      )}

      {!categoriesQuery.isLoading && !categoriesQuery.isError && categories.length > 0 && (
        <div className="overflow-hidden rounded-xl border border-slate-200 bg-white">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Tên thể loại</TableHead>
                <TableHead>Mô tả</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {categories.map((category) => (
                <TableRow key={category.Id}>
                  <TableCell className="font-medium">{category.Name}</TableCell>
                  <TableCell className="text-slate-600">
                    {category.Description ?? "—"}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}
    </div>
  )
}
