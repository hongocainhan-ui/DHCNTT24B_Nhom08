/**
 * Kịch bản chuyển động của linh vật, lặp lại mỗi LOOP giây:
 * núp sau logo → ló đầu bên phải → ló đầu phía trên → chạy ra sảnh → nhảy, vẫy tay kèm lời chào → chạy về núp.
 * x, y là tâm linh vật trên mặt phẳng ảnh (100 px của ảnh 2560×1440 = 1 đơn vị, gốc ở giữa ảnh).
 */
export const LOOP = 19.5
/** Thời điểm đang vẫy tay chào, dùng làm ảnh tĩnh khi người dùng tắt hiệu ứng chuyển động. */
export const STILL_TIME = 12

const HOME = { x: -0.58, y: 0.8, scale: 0.88 }
const STAGE = { x: 3.1, y: -2.35, scale: 1.2 }
const OUT_YAW = 0.95
const BACK_YAW = OUT_YAW + Math.PI

const clamp = (t: number) => Math.min(1, Math.max(0, t))
const lerp = (a: number, b: number, t: number) => a + (b - a) * t
function smooth(from: number, to: number, t: number) {
  const k = clamp((t - from) / (to - from))
  return k * k * (3 - 2 * k)
}
/** 0 → 1 → 0: vào trong [a, b], ra trong [c, d]. */
const pulse = (a: number, b: number, c: number, d: number, t: number) => smooth(a, b, t) - smooth(c, d, t)

export function motionAt(seconds: number) {
  const t = seconds % LOOP
  const peekRight = pulse(0.9, 1.5, 3.1, 3.5, t)
  const peekTop = pulse(4.3, 4.8, 6.2, 6.6, t)
  const goOut = clamp((t - 7.4) / 2)
  const goBack = clamp((t - 16.1) / 2)
  const away = goOut - goBack
  const run = pulse(7.3, 7.6, 9.2, 9.5, t) + pulse(15.9, 16.2, 18, 18.2, t)
  const hops = t > 9.7 && t < 10.9 ? Math.abs(Math.sin(((t - 9.7) / 0.6) * Math.PI)) * 0.55 : 0
  const yaw =
    OUT_YAW * pulse(7.2, 7.5, 9.2, 9.6, t) +
    BACK_YAW * smooth(15.7, 16.1, t) * (t < 18.5 ? 1 : 0) +
    0.35 * Math.sin((t - 10.9) * 1.5) * pulse(10.9, 11.4, 15.2, 15.7, t)

  return {
    x: lerp(HOME.x, STAGE.x, away) + 2.65 * peekRight + 2.05 * peekTop,
    y: lerp(HOME.y, STAGE.y, away) - 0.15 * peekRight + 1.0 * peekTop,
    scale: lerp(HOME.scale, STAGE.scale, away),
    roll: -0.32 * peekRight - 0.75 * peekTop,
    yaw,
    hop: hops,
    ground: away,
    run,
    stride: t * 15,
    wave: pulse(10.9, 11.2, 15.3, 15.6, t),
    /** Đang hiện bong bóng lời chào. */
    greeting: t > 10.8 && t < 15.6,
    blink: t % 2.7 > 2.55,
  }
}
