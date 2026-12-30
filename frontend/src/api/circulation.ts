import { apiClient } from "./client"

/**
 * API mượn / trả / phạt (R1, R2, R4, R5) — khớp CirculationControllers.cs.
 * Backend trả JSON camelCase, enum dạng chuỗi, DateOnly dạng "yyyy-MM-dd".
 */

export interface Paged<T> {
  items: T[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

export type LoanStatus = "Reserved" | "Borrowing" | "Returned" | "Cancelled" | "PickupExpired"
export type CardStatus = "Active" | "Expired" | "Locked" | "Revoked"
export type ReturnCondition = "Good" | "MinorDamage" | "HeavyDamage" | "Lost"
export type FineType = "Late" | "Damage" | "Lost"

export interface LoanReader {
  id: string
  readerCode: string
  name: string
  phone?: string | null
}

export interface ReaderBorrowStatus {
  readerId: string
  readerCode: string
  name: string
  photoUrl?: string | null
  cardNo: string
  cardStatus: CardStatus
  cardExpiresAt: string
  holding: number
  max: number
  hasOverdue: boolean
  unpaidFineTotal: number
  canBorrow: boolean
  denyCode?: string | null
  denyReason?: string | null
}

export interface CheckoutResult {
  loanId: string
  loanCode: string
  reader: { id: string; readerCode: string; name: string; holding: number; max: number }
  items: { loanItemId: string; barcode: string; title: string; borrowDate: string; dueDate: string }[]
}

export interface LookupLoanItem {
  loanItemId: string
  loanId: string
  loanCode: string
  barcode: string
  bookId: string
  title: string
  coverPrice: number
  reader: LoanReader
  borrowDate: string
  dueDate: string
  overdueDays: number
  expectedLateFee: number
  renewalCount: number
}

export interface Fine {
  id: string
  type: FineType
  overdueDays: number
  amount: number
  isPaid: boolean
  paidAt?: string | null
  createdAt: string
  loanItemId: string
  loanCode: string
  barcode: string
  title: string
  reader: LoanReader
}

export interface ReturnResult {
  loanItemId: string
  loanCode: string
  loanStatus: LoanStatus
  barcode: string
  title: string
  dueDate: string
  returnDate: string
  overdueDays: number
  copyStatus: string
  fines: Fine[]
  total: number
}

export interface LoanSummary {
  id: string
  code: string
  channel: "Counter" | "Online"
  status: LoanStatus
  createdAt: string
  reader: LoanReader
  itemCount: number
  activeCount: number
  overdueCount: number
  nextDueDate?: string | null
  pickupDeadline?: string | null
}

export interface LoanItem {
  id: string
  loanId: string
  loanCode: string
  bookId: string
  title: string
  barcode: string
  borrowDate?: string | null
  dueDate?: string | null
  returnDate?: string | null
  conditionAfter?: string | null
  renewalCount: number
  daysLeft?: number | null
  overdueDays: number
  expectedLateFee: number
  fineTotal: number
}

export interface LoanDetail {
  id: string
  code: string
  channel: "Counter" | "Online"
  status: LoanStatus
  createdAt: string
  cancelDeadline?: string | null
  pickupDeadline?: string | null
  reader: LoanReader
  items: LoanItem[]
}

export interface MyActiveItems {
  holding: number
  max: number
  unpaidFineTotal: number
  items: {
    item: LoanItem
    loanStatus: LoanStatus
    canRenew: boolean
    renewBlockedReason?: string | null
  }[]
}

export interface MyFines {
  unpaidTotal: number
  items: Fine[]
}

export interface LoanListParams {
  status?: LoanStatus
  overdue?: boolean
  q?: string
  page?: number
  pageSize?: number
}

export interface FineListParams {
  isPaid?: boolean
  q?: string
  page?: number
  pageSize?: number
}

async function get<T>(url: string, params?: object) {
  return (await apiClient.get<T>(url, { params })).data
}

async function post<T>(url: string, body?: object) {
  return (await apiClient.post<T>(url, body ?? {})).data
}

export const circulationApi = {
  // ----- Thủ thư -----
  scanCard: (qrToken: string) => post<ReaderBorrowStatus>("/circulation/scan-card", { qrToken }),
  checkout: (qrToken: string, barcodes: string[]) =>
    post<CheckoutResult>("/circulation/checkout", { qrToken, barcodes }),
  lookup: (barcode: string) => get<LookupLoanItem>("/circulation/lookup", { barcode }),
  returnItem: (loanItemId: string, condition: ReturnCondition) =>
    post<ReturnResult>(`/loan-items/${loanItemId}/return`, { condition }),
  loans: (params: LoanListParams) => get<Paged<LoanSummary>>("/loans", params),
  loan: (id: string) => get<LoanDetail>(`/loans/${id}`),
  handover: (loanId: string, qrToken: string) =>
    post<LoanDetail>(`/loans/${loanId}/handover`, { qrToken }),
  fines: (params: FineListParams) => get<Paged<Fine>>("/fines", params),
  payFine: (id: string) => post<Fine>(`/fines/${id}/pay`),

  // ----- Bạn đọc -----
  myActiveItems: () => get<MyActiveItems>("/me/loan-items/active"),
  myLoans: (page: number, pageSize: number) => get<Paged<LoanDetail>>("/me/loans", { page, pageSize }),
  myFines: () => get<MyFines>("/me/fines"),
  renew: (loanItemId: string) => post<LoanItem>(`/loan-items/${loanItemId}/renew`),
  reserve: (bookIds: string[], pickupDate: string | null) =>
    post<LoanDetail>("/loans", { bookIds, pickupDate }),
  cancelLoan: async (id: string) => (await apiClient.patch<LoanDetail>(`/loans/${id}/cancel`)).data,
}
