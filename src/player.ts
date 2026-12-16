import * as THREE from 'three'
import { height } from './land.ts'
import { createNavigation, spawn, type Point } from './navigation.ts'

export function createPlayer(navigation: ReturnType<typeof createNavigation>) {
  const group = new THREE.Group()
  const figure = new THREE.Group()
  const position = { ...spawn }
  const sphere = new THREE.SphereGeometry(1, 12, 8)
  const moss = new THREE.MeshLambertMaterial({ color: '#285a52' })
  const skin = new THREE.MeshLambertMaterial({ color: '#f2b687' })
  const hat = new THREE.MeshLambertMaterial({ color: '#edb86b' })
  const trim = new THREE.MeshLambertMaterial({ color: '#b55341' })
  const boot = new THREE.MeshLambertMaterial({ color: '#362d3b' })
  const bag = new THREE.MeshLambertMaterial({ color: '#b86b45' })

  function part(material: THREE.Material, x: number, y: number, z: number, sx: number, sy: number, sz: number) {
    const mesh = new THREE.Mesh(sphere, material)
    mesh.position.set(x, y, z)
    mesh.scale.set(sx, sy, sz)
    mesh.castShadow = true
    figure.add(mesh)
    return mesh
  }
  const feet = [-0.14, 0.14].map(x => ({
    shoe: part(boot, x, 0.11, 0.036, 0.097, 0.11, 0.15),
    arm: part(moss, x * 1.9, 0.45, 0, 0.08, 0.18, 0.08),
    hand: part(skin, x * 2.02, 0.31, 0, 0.054, 0.061, 0.055),
  }))
  const torso = new THREE.Group()
  torso.add(
    part(moss, 0, 0.43, 0, 0.23, 0.31, 0.16),
    part(bag, 0, 0.44, -0.185, 0.17, 0.22, 0.12),
    part(skin, 0, 0.78, 0.035, 0.178, 0.18, 0.17),
    part(boot, -0.061, 0.79, 0.187, 0.016, 0.019, 0.012),
    part(boot, 0.061, 0.79, 0.187, 0.016, 0.019, 0.012),
    part(hat, 0, 0.894, 0.028, 0.29, 0.046, 0.26),
    part(trim, 0, 0.935, 0.028, 0.184, 0.057, 0.174),
    part(hat, 0, 0.99, 0.028, 0.172, 0.102, 0.165),
  )
  figure.add(torso)
  group.add(figure)
  group.position.set(position.x, height(position.x, position.z), position.z)
  figure.rotation.y = 0.55

  const ring = new THREE.Mesh(new THREE.RingGeometry(0.36, 0.44, 42),
    new THREE.MeshBasicMaterial({ color: '#fff0bb', transparent: true, opacity: 0, side: THREE.DoubleSide, depthWrite: false }))
  ring.rotation.x = -Math.PI / 2
  ring.visible = false
  let path: Point[] = []
  let marker: Point | undefined
  let markerTime = 0, walkTime = 0

  function goTo(target: Point) {
    path = navigation.route(position, target)
    marker = path.at(-1)
    markerTime = 0
    ring.visible = Boolean(marker)
    if (marker) ring.position.set(marker.x, height(marker.x, marker.z) + 0.07, marker.z)
  }

  function update(dt: number, dx: number, dz: number) {
    const speed = 5.35 * dt
    const beforeX = position.x, beforeZ = position.z
    if (dx || dz) {
      path = []
      marker = undefined
      ring.visible = false
      const gain = speed / Math.hypot(dx, dz)
      const next = { x: position.x + dx * gain, z: position.z + dz * gain }
      if (navigation.canCross(position, next)) Object.assign(position, next)
      else {
        const xOnly = { x: next.x, z: position.z }
        const zOnly = { x: position.x, z: next.z }
        if (navigation.canCross(position, xOnly)) Object.assign(position, xOnly)
        else if (navigation.canCross(position, zOnly)) Object.assign(position, zOnly)
      }
    } else if (path.length) {
      let remaining = speed
      while (remaining > 0 && path.length) {
        const next = path[0], x = next.x - position.x, z = next.z - position.z
        const d = Math.hypot(x, z)
        if (d <= remaining) {
          Object.assign(position, next)
          path.shift()
          remaining -= d
        } else {
          position.x += x / d * remaining
          position.z += z / d * remaining
          remaining = 0
        }
      }
      if (!path.length) markerTime = 0
    }
    const moved = Math.hypot(position.x - beforeX, position.z - beforeZ)
    if (moved > 0.0001) {
      walkTime += moved * 4.35
      const yaw = Math.atan2(position.x - beforeX, position.z - beforeZ)
      const delta = yaw - figure.rotation.y
      figure.rotation.y += Math.atan2(Math.sin(delta), Math.cos(delta)) * (1 - Math.exp(-dt * 16))
    }
    feet.forEach(({ shoe, arm, hand }, i) => {
      const swing = moved > 0.0001 ? Math.sin(walkTime + i * Math.PI) : 0
      shoe.position.z = 0.036 + swing * 0.15
      shoe.position.y = 0.11 + Math.max(0, swing) * 0.10
      arm.position.z = -swing * 0.08
      hand.position.z = -swing * 0.13
    })
    torso.position.y = moved > 0.0001 ? Math.abs(Math.sin(walkTime)) * 0.06 : 0
    group.position.set(position.x, height(position.x, position.z), position.z)
    if (marker) {
      markerTime += dt
      ring.scale.setScalar(1 + 0.17 * Math.sin(markerTime * 4))
      ring.material.opacity = path.length ? 0.50 + 0.20 * Math.sin(markerTime * 4) : Math.max(0, 0.72 - markerTime * 1.5)
      if (!path.length && markerTime > 0.5) { marker = undefined; ring.visible = false }
    }
  }

  return { group, ring, position, goTo, update }
}
