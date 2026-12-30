import * as THREE from "three"
import { createMascot } from "./model"
import { motionAt, STILL_TIME } from "./motion"

/** Vùng của ảnh banner 2560×1440 mà canvas phủ lên (px của ảnh). */
export const STAGE_BOX = { x: 1000, y: 200, width: 1000, height: 1180 }

const HALF_HEIGHT = 1.95

interface MascotOptions {
  /** Đứng yên một tư thế thay vì chuyển động. */
  still: boolean
  /** Gọi khi lời chào cần hiện hoặc ẩn. */
  onGreeting: (visible: boolean) => void
}

/** Vẽ linh vật vào container; trả về hàm dọn dẹp. */
export function mountMascot(container: HTMLElement, { still, onGreeting }: MascotOptions) {
  const renderer = new THREE.WebGLRenderer({ alpha: true, antialias: true })
  renderer.domElement.style.cssText = "display:block;width:100%;height:100%"
  container.append(renderer.domElement)

  const scene = new THREE.Scene()
  scene.add(new THREE.HemisphereLight("#ffffff", "#c9b6c9", 2.1))
  const sun = new THREE.DirectionalLight("#fff6ea", 2)
  sun.position.set(-4, 7, 9)
  scene.add(sun)

  // Mặt phẳng z = 0 khớp đúng ảnh: 100 px = 1 đơn vị; canvas chỉ vẽ phần STAGE_BOX.
  const distance = 30
  const camera = new THREE.PerspectiveCamera(
    THREE.MathUtils.radToDeg(2 * Math.atan(7.2 / distance)),
    2560 / 1440,
    1,
    60,
  )
  camera.position.z = distance
  camera.setViewOffset(2560, 1440, STAGE_BOX.x, STAGE_BOX.y, STAGE_BOX.width, STAGE_BOX.height)

  const mascot = createMascot()
  const pivot = new THREE.Group()
  pivot.add(mascot.root)
  mascot.root.position.y = -HALF_HEIGHT
  scene.add(pivot)

  const shadow = new THREE.Mesh(
    new THREE.CircleGeometry(1, 40),
    new THREE.MeshBasicMaterial({ color: "#000000", transparent: true, depthWrite: false }),
  )
  shadow.renderOrder = -1
  scene.add(shadow)

  let greeting = false
  function draw(time: number) {
    const m = motionAt(time)
    if (m.greeting !== greeting) {
      greeting = m.greeting
      onGreeting(greeting)
    }
    pivot.position.set(m.x, m.y + m.hop, 0)
    pivot.rotation.set(0.1 * m.ground, 0, m.roll)
    pivot.scale.setScalar(m.scale)
    mascot.root.rotation.y = m.yaw
    mascot.setPose({ stride: m.stride, run: m.run, wave: m.wave, time, blink: m.blink })
    // Bóng nằm sau chân (z = -3) nên nhân bù phối cảnh để vẫn trùng vị trí bàn chân trên ảnh.
    const depth = (distance + 3) / distance
    shadow.position.set(m.x * depth, (m.y - (HALF_HEIGHT - 0.04) * m.scale) * depth, -3)
    const spread = m.scale * (1 - m.hop * 0.35)
    shadow.scale.set(1.15 * spread, 0.26 * spread, 1)
    shadow.material.opacity = 0.32 * Math.min(1, m.ground * 3)
    renderer.render(scene, camera)
  }

  let time = still ? STILL_TIME : 0
  let last = 0
  let frame = 0
  function tick(now: number) {
    // Bỏ khoảng dừng dài (đổi tab, cuộn khuất) để linh vật không nhảy cóc.
    time += Math.min(0.1, (now - last) / 1000)
    last = now
    draw(time)
    frame = requestAnimationFrame(tick)
  }

  const resize = new ResizeObserver(() => {
    if (!container.clientWidth) return
    renderer.setPixelRatio(Math.min(2, window.devicePixelRatio))
    renderer.setSize(container.clientWidth, container.clientHeight, false)
    draw(time)
  })
  resize.observe(container)

  // Chỉ chạy khi banner đang nằm trong màn hình.
  const visibility = new IntersectionObserver(([entry]) => {
    cancelAnimationFrame(frame)
    if (entry.isIntersecting && !still) {
      last = performance.now()
      frame = requestAnimationFrame(tick)
    }
  })
  visibility.observe(container)

  return () => {
    cancelAnimationFrame(frame)
    resize.disconnect()
    visibility.disconnect()
    scene.traverse((object) => {
      if (!(object instanceof THREE.Mesh)) return
      object.geometry.dispose()
      const material = object.material as THREE.MeshStandardMaterial
      material.map?.dispose()
      material.dispose()
    })
    renderer.dispose()
    renderer.domElement.remove()
  }
}
