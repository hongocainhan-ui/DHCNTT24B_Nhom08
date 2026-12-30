import { useState } from "react"
import { useQuery } from "@tanstack/react-query"
import { circulationApi } from "@/api/circulation"
import { DataState } from "@/components/shared/DataState"
import { Pagination } from "@/components/shared/Pagination"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { formatDateTime, formatMoney } from "@/lib/format"
import { fineReason } from "@/lib/labels"
import { PayFineButton } from "./PayFineButton"

export function FinesTable({ isPaid, q }: { isPaid: boolean; q: string }) {
  const [page, setPage] = useState(1)
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ["fines", isPaid, q, page],
    queryFn: () => circulationApi.fines({ isPaid, q: q || undefined, page, pageSize: 20 }),
    staleTime: 0,
  })

  return (
    <DataState
      isLoading={isLoading}
      error={error}
      isEmpty={data?.items.length === 0}
      emptyText={q ? "Không có khoản phạt nào khớp từ khóa." : isPaid ? "Chưa thu khoản phạt nào." : "Không còn khoản phạt nào chưa thu."}
      onRetry={refetch}
    >
      <div className="overflow-hidden rounded-xl border border-slate-200 bg-white">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Bạn đọc</TableHead>
              <TableHead>Sách</TableHead>
              <TableHead>Lý do</TableHead>
              <TableHead className="text-right">Số tiền</TableHead>
              <TableHead>{isPaid ? "Thu lúc" : "Phát sinh"}</TableHead>
              {!isPaid && <TableHead className="text-right">Thao tác</TableHead>}
            </TableRow>
          </TableHeader>
          <TableBody>
            {data?.items.map((fine) => (
              <TableRow key={fine.id}>
                <TableCell>
                  <p className="font-medium">{fine.reader.name}</p>
                  <p className="text-xs text-slate-500">{fine.reader.readerCode}</p>
                </TableCell>
                <TableCell className="max-w-72">
                  <p className="truncate">{fine.title}</p>
                  <p className="text-xs text-slate-500">
                    {fine.barcode} · {fine.loanCode}
                  </p>
                </TableCell>
                <TableCell>{fineReason(fine)}</TableCell>
                <TableCell className="text-right font-semibold">{formatMoney(fine.amount)}</TableCell>
                <TableCell>{formatDateTime(isPaid ? fine.paidAt : fine.createdAt)}</TableCell>
                {!isPaid && (
                  <TableCell className="text-right">
                    <PayFineButton fine={fine} />
                  </TableCell>
                )}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </div>
      <Pagination page={page} totalPages={data?.totalPages ?? 1} onPageChange={setPage} />
    </DataState>
  )
}
