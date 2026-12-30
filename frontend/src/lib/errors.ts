import { toast } from "sonner"
import { ApiError } from "@/api/client"

/** "Chỉ được giữ tối đa 5 cuốn… (BR-21)": kèm mã quy tắc để đối chiếu với spec. */
export function errorText(error: Error) {
  return error instanceof ApiError && error.code?.startsWith("BR-")
    ? `${error.message} (${error.code})`
    : error.message
}

export function toastError(error: Error) {
  toast.error(errorText(error))
}
