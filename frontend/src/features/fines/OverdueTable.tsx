import { useState } from "react"
import { useQuery } from "@tanstack/react-query"
import { circulationApi } from "@/api/circulation"
import { DataState } from "@/components/shared/DataState"
import { LoanItemBadge } from "@/components/shared/LoanBadge"
import { Pagination } from "@/components/shared/Pagination"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { formatDate, formatMoney } from "@/lib/format"

export function OverdueTable({ q }: { q: string }) {
  const [page, setPage] = useState(1)
  const [openId, setOpenId] = useState<string | null>(null)
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ["loans", "overdue", q, page],
    queryFn: () => circulationApi.loans({ overdue: true, q: q || undefined, page, pageSize: 20 }),
    staleTime: 0,
  })

  return (
    <DataState
      isLoading={isLoading}
      error={error}
      isEmpty={data?.items.length === 0}
      emptyText={q ? "Không có phiếu quá hạn nào khớp từ khóa." : "Không có phiếu nào quá hạn."}
      onRetry={refetch}
    >
      <div className="overflow-hidden rounded-xl border border-slate-200 bg-white">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Phiếu</TableHead>
              <TableHead>Bạn đọc</TableHead>
              <TableHead>Điện thoại</TableHead>
              <TableHead>Hạn trả sớm nhất</TableHead>
              <TableHead className="text-right">Quá hạn / đang giữ</TableHead>
              <TableHead className="text-right">Thao tác</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {data?.items.map((loan) => (
              <TableRow key={loan.id}>
                <TableCell className="font-medium">{loan.code}</TableCell>
                <TableCell>
                  <p className="font-medium">{loan.reader.name}</p>
                  <p className="text-xs text-slate-500">{loan.reader.readerCode}</p>
                </TableCell>
                <TableCell>{loan.reader.phone ?? "—"}</TableCell>
                <TableCell className="text-red-700">{formatDate(loan.nextDueDate)}</TableCell>
                <TableCell className="text-right">
                  {loan.overdueCount} / {loan.activeCount} cuốn
                </TableCell>
                <TableCell className="text-right">
                  <Button variant="ghost" size="sm" onClick={() => setOpenId(loan.id)}>
                    Chi tiết
                  </Button>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </div>
      <Pagination page={page} totalPages={data?.totalPages ?? 1} onPageChange={setPage} />
      <LoanDialog loanId={openId} onClose={() => setOpenId(null)} />
    </DataState>
  )
}

function LoanDialog({ loanId, onClose }: { loanId: string | null; onClose: () => void }) {
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ["loan", loanId],
    queryFn: () => circulationApi.loan(loanId!),
    enabled: loanId !== null,
    staleTime: 0,
  })

  return (
    <Dialog open={loanId !== null} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>Phiếu {data?.code ?? "mượn"}</DialogTitle>
          <DialogDescription>
            {data ? `${data.reader.name} (${data.reader.readerCode})` : "Đang tải chi tiết phiếu…"}
          </DialogDescription>
        </DialogHeader>
        <DataState isLoading={isLoading} error={error} isEmpty={false} emptyText="" onRetry={refetch}>
          <ul className="divide-y divide-slate-100">
            {data?.items.map((item) => (
              <li key={item.id} className="flex items-start justify-between gap-3 py-2">
                <div className="min-w-0">
                  <p className="font-medium">{item.title}</p>
                  <p className="text-xs text-slate-500">
                    {item.barcode} · Hạn {formatDate(item.dueDate)}
                  </p>
                  {item.expectedLateFee > 0 && (
                    <p className="text-xs text-red-700">
                      Trễ {item.overdueDays} ngày · dự kiến {formatMoney(item.expectedLateFee)}
                    </p>
                  )}
                </div>
                <LoanItemBadge item={item} />
              </li>
            ))}
          </ul>
        </DataState>
      </DialogContent>
    </Dialog>
  )
}
