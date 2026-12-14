export type LoanBadgeKey = 'borrowing' | 'due_soon' | 'overdue' | 'returned'
export type QrBadgeKey = 'valid' | 'expired' | 'locked' | 'invalid'
export type CopyStatusKey = 'Available' | 'OnHold' | 'Borrowed' | 'Withdrawn'

export const LOAN_STATUS_STYLES: Record<
  LoanBadgeKey,
  { label: string; className: string }
> = {
  borrowing: {
    label: 'Đang mượn',
    className: 'border-emerald-200 bg-emerald-50 text-emerald-700',
  },
  due_soon: {
    label: 'Sắp hết hạn',
    className: 'border-amber-200 bg-amber-50 text-amber-700',
  },
  overdue: {
    label: 'Quá hạn',
    className: 'border-red-200 bg-red-50 text-red-700',
  },
  returned: {
    label: 'Đã trả',
    className: 'border-slate-200 bg-slate-100 text-slate-600',
  },
}

export const QR_STATUS_STYLES: Record<
  QrBadgeKey,
  { label: string; className: string }
> = {
  valid: {
    label: 'Hợp lệ',
    className: 'border-emerald-200 bg-emerald-50 text-emerald-700',
  },
  expired: {
    label: 'Hết hạn',
    className: 'border-amber-200 bg-amber-50 text-amber-700',
  },
  locked: {
    label: 'Bị khóa / Đã hủy',
    className: 'border-red-200 bg-red-50 text-red-700',
  },
  invalid: {
    label: 'QR giả / QR cũ',
    className: 'border-red-200 bg-red-50 text-red-700',
  },
}

export const COPY_STATUS_STYLES: Record<
  CopyStatusKey,
  { label: string; className: string }
> = {
  Available: {
    label: 'Sẵn sàng',
    className: 'border-emerald-200 bg-emerald-50 text-emerald-700',
  },
  OnHold: {
    label: 'Giữ chỗ',
    className: 'border-amber-200 bg-amber-50 text-amber-700',
  },
  Borrowed: {
    label: 'Đang mượn',
    className: 'border-blue-200 bg-blue-50 text-blue-700',
  },
  Withdrawn: {
    label: 'Đã thanh lý',
    className: 'border-slate-200 bg-slate-100 text-slate-600',
  },
}