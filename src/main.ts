import * as THREE from 'three'
import { createFoliage } from './foliage.ts'
import { createIsland } from './island.ts'
import { createNavigation } from './navigation.ts'
import { createPlayer } from './player.ts'
import { createWater } from './water.ts'
import './style.css'

const canvas = document.querySelector<HTMLCanvasElement>('#island')!
const status = document.querySelector<HTMLParagraphElement>('#status')!
const view = document.querySelector<HTMLButtonElement>('#view')!

function start() {
  const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'default' })
  renderer.shadowMap.enabled = true
  renderer.shadowMap.type = THREE.PCFShadowMap
  renderer.shadowMap.autoUpdate = false
  const scene = new THREE.Scene()
  scene.background = new THREE.Color('#105d85')
  scene.add(new THREE.HemisphereLight('#fff4dd', '#90a8bb', 1.35))
  const sun = new THREE.DirectionalLight('#fff0d6', 2.0)
  sun.position.set(-24, 40, 17)
  sun.castShadow = true
  const coarse = matchMedia('(pointer: coarse)').matches
  sun.shadow.mapSize.setScalar(coarse ? 1024 : 2048)
  Object.assign(sun.shadow.camera, { left: -28, right: 28, top: 27, bottom: -27, near: 2, far: 82 })
  sun.shadow.normalBias = 0.10
  sun.shadow.bias = -0.00022
  scene.add(sun)

  const { mesh: land, depthMap } = createIsland()
  const water = createWater(depthMap)
  const foliage = createFoliage()
  const player = createPlayer(createNavigation(foliage.obstacles))
  scene.add(land, water.mesh, foliage.group, player.group, player.ring)

  const camera = new THREE.PerspectiveCamera(34, 1, 0.5, 260)
  const offset = new THREE.Vector3(0, 0.84, 0.54).normalize()
  const focus = new THREE.Vector3(0, 2.2, -0.7)
  const desired = new THREE.Vector3()
  let zoom = 0, currentZoom = 0
  let overviewDistance = 78
  const closeDistance = 15
  const keys = new Set<string>()
  const movement = new Set(['w', 'a', 's', 'd', 'arrowup', 'arrowdown', 'arrowleft', 'arrowright'])
  const pointers = new Map<number, { x: number; y: number }>()
  const ray = new THREE.Raycaster()
  const ndc = new THREE.Vector2()
  let mayTap = false
  let startX = 0, startY = 0
  let pinch = 0

  function changeZoom(next: number) {
    zoom = THREE.MathUtils.clamp(next, 0, 1)
    const label = zoom > 0.25 ? 'Return to island overview' : 'Zoom in'
    view.setAttribute('aria-label', label)
    view.title = label
  }

  function frameCamera(dt: number) {
    currentZoom = THREE.MathUtils.lerp(currentZoom, zoom, 1 - Math.exp(-dt * 7.5))
    const follow = THREE.MathUtils.smoothstep(currentZoom, 0.01, 0.94)
    desired.set(
      player.position.x * follow,
      THREE.MathUtils.lerp(2.2, player.group.position.y + 0.45, follow),
      THREE.MathUtils.lerp(-0.7, player.position.z, follow),
    )
    focus.lerp(desired, 1 - Math.exp(-dt * 5.5))
    camera.position.copy(offset).multiplyScalar(THREE.MathUtils.lerp(overviewDistance, closeDistance, currentZoom)).add(focus)
    camera.lookAt(focus)
    camera.updateMatrixWorld()
  }

  function resize() {
    const width = canvas.clientWidth || 1, height = canvas.clientHeight || 1
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, coarse ? 1.35 : 1.7))
    renderer.setSize(width, height, false)
    camera.aspect = width / height
    overviewDistance = Math.max(78, 77 / camera.aspect)
    camera.far = Math.max(260, overviewDistance + 200)
    camera.updateProjectionMatrix()
    frameCamera(0)
  }

  function groundTap(x: number, y: number) {
    const bounds = canvas.getBoundingClientRect()
    ndc.set((x - bounds.left) / bounds.width * 2 - 1, 1 - (y - bounds.top) / bounds.height * 2)
    ray.setFromCamera(ndc, camera)
    const hit = ray.intersectObject(land, false)[0]
    if (hit && hit.point.y >= 0) player.goTo(hit.point)
  }

  const pinchDistance = () => {
    const [a, b] = pointers.values()
    return a && b ? Math.hypot(a.x - b.x, a.y - b.y) : 0
  }
  canvas.addEventListener('pointerdown', event => {
    if (event.button !== 0) return
    canvas.setPointerCapture(event.pointerId)
    pointers.set(event.pointerId, { x: event.clientX, y: event.clientY })
    mayTap = pointers.size === 1
    startX = event.clientX
    startY = event.clientY
    pinch = pinchDistance()
  })
  canvas.addEventListener('pointermove', event => {
    if (!pointers.has(event.pointerId)) return
    pointers.set(event.pointerId, { x: event.clientX, y: event.clientY })
    if (Math.hypot(event.clientX - startX, event.clientY - startY) > 8) mayTap = false
    const next = pinchDistance()
    if (next > 6 && pinch > 6) changeZoom(zoom + Math.log(next / pinch) * 1.12)
    pinch = next
  })
  function release(event: PointerEvent) {
    if (!pointers.has(event.pointerId)) return
    if (event.type === 'pointerup' && mayTap && pointers.size === 1) groundTap(event.clientX, event.clientY)
    pointers.delete(event.pointerId)
    mayTap = false
    pinch = pinchDistance()
  }
  canvas.addEventListener('pointerup', release)
  canvas.addEventListener('pointercancel', release)
  canvas.addEventListener('lostpointercapture', release)
  canvas.addEventListener('wheel', event => {
    event.preventDefault()
    const delta = event.deltaY * (event.deltaMode === 1 ? 16 : event.deltaMode === 2 ? canvas.clientHeight : 1)
    changeZoom(zoom - delta * 0.0013)
  }, { passive: false })
  view.addEventListener('click', () => changeZoom(zoom > 0.25 ? 0 : 0.89))
  window.addEventListener('keydown', event => {
    const key = event.key.toLowerCase()
    if (!movement.has(key) || event.metaKey || event.ctrlKey || event.altKey) return
    event.preventDefault()
    keys.add(key)
  })
  window.addEventListener('keyup', event => keys.delete(event.key.toLowerCase()))
  window.addEventListener('blur', () => keys.clear())
  window.addEventListener('resize', resize)
  canvas.addEventListener('webglcontextlost', event => {
    event.preventDefault()
    status.textContent = 'The graphics connection was interrupted. Reload to return to the island.'
    status.hidden = false
    renderer.setAnimationLoop(null)
  })
  resize()
  const has = (a: string, b: string) => Number(keys.has(a) || keys.has(b))
  let previous = 0, time = 0, lastShadow = -Infinity
  const shadowAt = new THREE.Vector3(Infinity, 0, 0)
  renderer.setAnimationLoop(now => {
    const dt = previous ? Math.min(0.04, (now - previous) / 1000) : 0
    previous = now
    time += dt
    player.update(dt, has('d', 'arrowright') - has('a', 'arrowleft'), has('s', 'arrowdown') - has('w', 'arrowup'))
    frameCamera(dt)
    water.update(time)
    foliage.update(time)
    if (time - lastShadow > 0.06 && shadowAt.distanceToSquared(player.group.position) > 0.012) {
      renderer.shadowMap.needsUpdate = true
      shadowAt.copy(player.group.position)
      lastShadow = time
    }
    renderer.render(scene, camera)
    status.hidden = true
  })
}

try {
  start()
} catch (error) {
  console.error(error)
  status.textContent = 'The island could not load. Try a browser with WebGL 2 and hardware acceleration enabled.'
  view.hidden = true
}
