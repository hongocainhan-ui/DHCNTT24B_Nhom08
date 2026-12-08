import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'

function App() {
  return (
    <main className="flex min-h-screen flex-col items-center justify-center gap-4 bg-slate-50 p-6 text-center">
      <Badge variant="secondary">UniLib v2.1 • Tuần 1 / Ngày 1</Badge>
      <h1 className="text-3xl font-bold tracking-tight text-slate-900">
        Hệ thống quản lý thư viện UniLib
      </h1>
      <p className="max-w-md text-sm text-slate-600">
        Khung Front end React 19 + TypeScript + Vite + Tailwind CSS v4 + shadcn/ui đã sẵn sàng.
      </p>
      <Button type="button">Bắt đầu Tuần 1</Button>
    </main>
  )
}

export default App
