import * as THREE from "three"

/** Dựng linh vật bông sen bằng hình khối three.js: gốc tọa độ ở bàn chân, cao khoảng 4 đơn vị, mặt nhìn về +z. */

const PINK_LIGHT = "#fb9cc4"
const PINK = "#f272a9"
const PINK_DARK = "#d42a72"
const GREEN = "#6fb63a"
const GREEN_DARK = "#4a8f27"
const SKIN = "#ffd88a"

function matte(color: string) {
  return new THREE.MeshStandardMaterial({ color, roughness: 0.6 })
}

function mesh(geometry: THREE.BufferGeometry, material: THREE.Material) {
  return new THREE.Mesh(geometry, material)
}

interface PetalOptions {
  /** Góc quanh trục đứng; 0 là phía trước mặt. */
  angle: number
  width: number
  bottom: number
  height: number
  /** Bán kính ở gốc, điểm kéo phình ở giữa, và ở đầu nhọn. */
  radii: [number, number, number]
  base: string
  tip: string
}

function petal({ angle, width, bottom, height, radii, base, tip }: PetalOptions) {
  const cols = 14
  const rows = 22
  const positions: number[] = []
  const colors: number[] = []
  const indices: number[] = []
  const from = new THREE.Color(base)
  const to = new THREE.Color(tip)
  const [r0, r1, r2] = radii

  for (let j = 0; j <= rows; j++) {
    const v = j / rows
    const radius = r0 * (1 - v) ** 2 + 2 * r1 * v * (1 - v) + r2 * v * v
    const half = width * (1 - v ** 2.4) ** 0.8 * (0.6 + 0.4 * Math.sin(Math.PI * Math.min(1, v * 1.1)))
    const color = from.clone().lerp(to, v)
    for (let i = 0; i <= cols; i++) {
      const u = (i / cols) * 2 - 1
      const theta = angle + u * half
      // Mép cánh hơi khum vào trong cho có khối.
      const r = radius * (1 - 0.06 * u * u)
      positions.push(Math.sin(theta) * r, bottom + height * v, Math.cos(theta) * r)
      const edge = color.clone().lerp(from, 0.35 * u ** 4)
      colors.push(edge.r, edge.g, edge.b)
      if (i < cols && j < rows) {
        const a = j * (cols + 1) + i
        const b = a + cols + 1
        indices.push(a, a + 1, b, b, a + 1, b + 1)
      }
    }
  }

  const geometry = new THREE.BufferGeometry()
  geometry.setAttribute("position", new THREE.Float32BufferAttribute(positions, 3))
  geometry.setAttribute("color", new THREE.Float32BufferAttribute(colors, 3))
  geometry.setIndex(indices)
  geometry.computeVertexNormals()
  return mesh(
    geometry,
    new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.55, side: THREE.DoubleSide }),
  )
}

function canvasTexture(width: number, height: number, draw: (ctx: CanvasRenderingContext2D) => void) {
  const canvas = document.createElement("canvas")
  canvas.width = width
  canvas.height = height
  const ctx = canvas.getContext("2d")
  if (ctx) draw(ctx)
  const texture = new THREE.CanvasTexture(canvas)
  texture.colorSpace = THREE.SRGBColorSpace
  texture.anisotropy = 4
  return texture
}

function faceTexture(eyesOpen: boolean) {
  return canvasTexture(1024, 820, (ctx) => {
    const ellipse = (x: number, y: number, rx: number, ry: number, fill: string, tilt = 0) => {
      ctx.fillStyle = fill
      ctx.beginPath()
      ctx.ellipse(x, y, rx, ry, tilt, 0, Math.PI * 2)
      ctx.fill()
    }
    ctx.lineCap = "round"
    for (const side of [-1, 1]) {
      const x = 512 + side * 215
      ellipse(512 + side * 330, 500, 62, 36, "rgba(240, 60, 110, .6)")
      ctx.strokeStyle = "#7a1f45"
      ctx.lineWidth = 13
      ctx.beginPath()
      ctx.arc(x, 285, 78, Math.PI * 1.3, Math.PI * 1.7)
      ctx.stroke()
      if (eyesOpen) {
        ellipse(x, 372, 72, 100, "#151b45")
        ellipse(x, 412, 50, 52, "#2d59b8")
        ellipse(x, 388, 40, 50, "#151b45")
        ellipse(x - 22, 328, 27, 34, "#ffffff", 0.3)
        ellipse(x + 26, 420, 13, 15, "#ffffff")
      } else {
        ctx.strokeStyle = "#151b45"
        ctx.lineWidth = 20
        ctx.beginPath()
        ctx.arc(x, 420, 66, Math.PI * 1.15, Math.PI * 1.85)
        ctx.stroke()
      }
    }
    // Miệng cười mở
    ctx.beginPath()
    ctx.moveTo(405, 520)
    ctx.quadraticCurveTo(512, 556, 619, 520)
    ctx.quadraticCurveTo(604, 668, 512, 668)
    ctx.quadraticCurveTo(420, 668, 405, 520)
    ctx.closePath()
    ctx.save()
    ctx.fillStyle = "#8c1534"
    ctx.fill()
    ctx.clip()
    ellipse(512, 668, 78, 52, "#ff6f7f")
    ctx.fillStyle = "#ffffff"
    ctx.beginPath()
    ctx.moveTo(405, 512)
    ctx.quadraticCurveTo(512, 556, 619, 512)
    ctx.lineTo(600, 556)
    ctx.quadraticCurveTo(512, 588, 424, 556)
    ctx.fill()
    ctx.restore()
  })
}

function leafTexture() {
  return canvasTexture(1024, 512, (ctx) => {
    ctx.fillStyle = GREEN
    ctx.fillRect(0, 0, 1024, 512)
    ctx.strokeStyle = GREEN_DARK
    ctx.lineWidth = 7
    // Gân lá: một gân giữa và các gân tỏa hai bên, lặp quanh thân.
    for (let k = 0; k < 4; k++) {
      const x = 128 + k * 256
      ctx.beginPath()
      ctx.moveTo(x, 60)
      ctx.lineTo(x, 470)
      for (const y of [120, 210, 300]) {
        for (const side of [-1, 1]) {
          ctx.moveTo(x, y)
          ctx.quadraticCurveTo(x + side * 60, y + 40, x + side * 105, y + 120)
        }
      }
      ctx.stroke()
    }
  })
}

function limb(length: number, radius: number, endScale: [number, number, number], endZ = 0) {
  const group = new THREE.Group()
  const skin = matte(SKIN)
  const tube = mesh(new THREE.CapsuleGeometry(radius, length, 6, 16), skin)
  tube.position.y = -length / 2
  const end = mesh(new THREE.SphereGeometry(1, 20, 16), skin)
  end.scale.set(...endScale)
  end.position.set(0, -length, endZ)
  group.add(tube, end)
  return group
}

function schoolThings() {
  const group = new THREE.Group()
  const book = (color: string, z: number, tilt: number) => {
    const one = new THREE.Group()
    const cover = matte(color)
    const front = mesh(new THREE.BoxGeometry(0.74, 0.96, 0.03), cover)
    const back = front.clone()
    front.position.z = 0.08
    back.position.z = -0.08
    const pages = mesh(new THREE.BoxGeometry(0.69, 0.9, 0.13), matte("#fffaf0"))
    one.add(front, back, pages)
    one.position.z = z
    one.rotation.z = tilt
    return one
  }
  const ruler = mesh(
    new THREE.BoxGeometry(1.35, 0.2, 0.03),
    new THREE.MeshStandardMaterial({
      roughness: 0.4,
      map: canvasTexture(540, 80, (ctx) => {
        ctx.fillStyle = "#4aa8e0"
        ctx.fillRect(0, 0, 540, 80)
        ctx.fillStyle = "#12507f"
        for (let i = 0; i < 26; i++) ctx.fillRect(12 + i * 20, 0, 4, i % 5 === 0 ? 44 : 26)
      }),
    }),
  )
  ruler.position.set(0.1, -0.12, 0.24)
  ruler.rotation.z = 0.4
  group.add(book("#e4483c", -0.1, -0.12), book("#5bb8ec", 0.08, 0.08), ruler)
  return group
}

export interface MascotPose {
  /** Pha bước chạy (radian) và độ mạnh 0–1. */
  stride: number
  run: number
  /** 0–1: giơ tay vẫy. */
  wave: number
  time: number
  blink: boolean
}

export function createMascot() {
  const root = new THREE.Group()

  const body = new THREE.Group()
  root.add(body)
  const torso = mesh(
    new THREE.SphereGeometry(1, 40, 28),
    new THREE.MeshStandardMaterial({ map: leafTexture(), roughness: 0.6 }),
  )
  torso.position.y = 1.08
  // Đưa một gân giữa ra đúng phía trước.
  torso.rotation.y = -Math.PI / 4
  torso.scale.set(0.86, 0.82, 0.86)
  body.add(torso)

  const legs = [-1, 1].map((side) => {
    const leg = limb(0.38, 0.21, [0.25, 0.17, 0.36], 0.1)
    leg.position.set(side * 0.38, 0.55, 0)
    root.add(leg)
    return leg
  })

  const freeArm = limb(0.55, 0.16, [0.21, 0.21, 0.2])
  freeArm.position.set(-0.74, 1.4, 0.1)
  const bookArm = limb(0.6, 0.16, [0.21, 0.21, 0.2])
  bookArm.position.set(0.74, 1.35, 0.15)
  bookArm.rotation.set(-1.15, 0, 0.12)
  const things = schoolThings()
  things.position.set(0.72, 1.32, 0.86)
  things.rotation.set(-0.1, -0.15, -0.12)
  body.add(freeArm, bookArm, things)

  const head = new THREE.Group()
  head.position.y = 2.38
  body.add(head)
  const skull = mesh(new THREE.SphereGeometry(1.05, 48, 36), matte(PINK_LIGHT))
  head.add(skull)

  const openEyes = faceTexture(true)
  const closedEyes = faceTexture(false)
  const faceMaterial = new THREE.MeshStandardMaterial({
    map: openEyes,
    transparent: true,
    roughness: 0.5,
    polygonOffset: true,
    polygonOffsetFactor: -2,
  })
  head.add(mesh(new THREE.SphereGeometry(1.056, 40, 32, Math.PI / 2 - 1, 2, 0.8, 1.6), faceMaterial))

  for (const angle of [Math.PI, 2.5, -2.5, 1.9, -1.9]) {
    head.add(
      petal({ angle, width: 0.62, bottom: -1, height: 2.6, radii: [0.5, 1.95, 0.3], base: PINK_DARK, tip: PINK }),
    )
  }
  for (const side of [-1, 1]) {
    head.add(
      petal({
        angle: side * 1.3,
        width: 0.5,
        bottom: -1,
        height: 2,
        radii: [0.5, 1.75, 1.6],
        base: PINK_DARK,
        tip: PINK,
      }),
      petal({
        angle: side * 0.95,
        width: 0.6,
        bottom: 0.15,
        height: 1.65,
        radii: [1.02, 1.35, 0.45],
        base: PINK,
        tip: PINK_DARK,
      }),
      petal({
        angle: side * 0.42,
        width: 0.55,
        bottom: 0.45,
        height: 1.4,
        radii: [0.96, 1.12, 0.2],
        base: PINK_LIGHT,
        tip: PINK,
      }),
    )
  }
  head.add(
    petal({ angle: 0, width: 0.5, bottom: 0.52, height: 1.05, radii: [0.94, 1.12, 0.4], base: PINK_LIGHT, tip: PINK_DARK }),
  )

  function setPose({ stride, run, wave, time, blink }: MascotPose) {
    const swing = Math.sin(stride)
    legs[0].rotation.x = swing * 1.05 * run
    legs[1].rotation.x = -swing * 1.05 * run
    body.position.y = Math.abs(Math.cos(stride)) * 0.16 * run + Math.sin(time * 2.6) * 0.025
    body.rotation.x = 0.16 * run
    body.rotation.z = swing * 0.05 * run
    // Tay phải: buông → vung khi chạy → giơ cao khi vẫy.
    freeArm.rotation.x = -swing * 1.1 * run
    freeArm.rotation.z = -0.45 - wave * (2.1 + Math.sin(time * 11) * 0.38)
    head.rotation.z = Math.sin(time * 2.1) * 0.045 + wave * 0.1
    head.rotation.x = -0.12 * run
    faceMaterial.map = blink ? closedEyes : openEyes
  }

  return { root, setPose }
}
