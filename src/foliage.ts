import * as THREE from 'three'
import { height, noise, pondDistance, random, slope } from './land.ts'

type Item = [x: number, y: number, z: number, sx: number, sy: number, sz: number, angle: number, color: string, tilt?: number]

function batch(geometry: THREE.BufferGeometry, items: Item[], shadow = false, wind = 0) {
  const material = new THREE.MeshLambertMaterial({ side: THREE.DoubleSide })
  const clock = { value: 0 }
  if (wind) {
    material.onBeforeCompile = shader => {
      shader.uniforms.breezeTime = clock
      shader.vertexShader = 'uniform float breezeTime;\n' + shader.vertexShader.replace(
        '#include <begin_vertex>',
        `#include <begin_vertex>
        vec3 root = instanceMatrix[3].xyz;
        float sway = sin(breezeTime * 1.55 + root.x * 0.45 + root.z * 0.32);
        transformed.x += sway * max(0.0, position.y + 0.15) * ${wind.toFixed(2)};`,
      )
    }
    material.customProgramCacheKey = () => `breeze:${wind}`
  }
  const mesh = new THREE.InstancedMesh(geometry, material, items.length)
  const pose = new THREE.Object3D(), color = new THREE.Color()
  items.forEach(([x, y, z, sx, sy, sz, angle, tint, tilt = 0], i) => {
    pose.position.set(x, y, z)
    pose.scale.set(sx, sy, sz)
    pose.rotation.set(0, angle, tilt, 'YXZ')
    pose.updateMatrix()
    mesh.setMatrixAt(i, pose.matrix)
    mesh.setColorAt(i, color.set(tint))
  })
  mesh.castShadow = shadow
  mesh.receiveShadow = true
  return { mesh, clock }
}

function blades() {
  const points: number[] = []
  for (let i = 0; i < 3; i++) {
    const a = i * 2.4, x = Math.cos(a), z = Math.sin(a)
    points.push(x * 0.08 - z * 0.055, 0, z * 0.08 + x * 0.055,
      x * 0.08 + z * 0.055, 0, z * 0.08 - x * 0.055, x * 0.34, 1 - i * 0.18, z * 0.34)
  }
  const shape = new THREE.BufferGeometry()
  shape.setAttribute('position', new THREE.Float32BufferAttribute(points, 3))
  shape.computeVertexNormals()
  return shape
}

export function createFoliage() {
  const rand = random(49838)
  const choose = (colors: string[]) => colors[Math.floor(rand() * colors.length)]
  const angle = () => rand() * Math.PI * 2
  const group = new THREE.Group()
  const trunks: Item[] = [], leaves: Item[] = [], grass: Item[] = [], blooms: Item[] = []
  const reeds: Item[] = [], reedHeads: Item[] = [], rocks: Item[] = [], pebbles: Item[] = []
  const obstacles: { x: number; z: number; radius: number }[] = []
  const treeColors = ['#315e36', '#4c7537', '#58883d', '#689442', '#7c9f40', '#a7b94e']
  const shrubColors = ['#446e3b', '#5f8839', '#79953f', '#8ca548']

  for (let i = 0; i < 920 && obstacles.length < 62; i++) {
    const x = (rand() - 0.5) * 41, z = (rand() - 0.5) * 39, y = height(x, z)
    if (y < 1.1 || y > 4.8 || slope(x, z) > 0.63 || Math.hypot(x - 2, z - 6) < 4.9
      || obstacles.some(tree => Math.hypot(tree.x - x, tree.z - z) < 2.25)
      || noise(x * 0.12 + 11, z * 0.12) < 0.43) continue
    const s = 0.67 + rand() * 0.72
    obstacles.push({ x, z, radius: 0.25 * s })
    trunks.push([x, y + 0.81 * s, z, 0.16 * s, 1.76 * s, 0.16 * s, angle(), '#795a39'])
    for (let j = 0; j < 8; j++) {
      const a = j * 2.4, r = j === 7 ? 0 : (0.53 + rand() * 0.43) * s
      const canopy = (0.64 + rand() * 0.48) * s
      const tint = j === 7 ? treeColors[5] : treeColors[(j + Math.floor(rand() * 3)) % 5]
      leaves.push([x + Math.cos(a) * r, y + (1.40 + j * 0.14) * s, z + Math.sin(a) * r,
        canopy, canopy * (0.77 + rand() * 0.27), canopy * (0.8 + rand() * 0.3), angle(), tint])
    }
  }

  for (let i = 0; i < 405; i++) {
    const x = (rand() - 0.5) * 40, z = (rand() - 0.5) * 37, y = height(x, z)
    if (y < 1.03 || y > 4.0 || slope(x, z) > 0.78 || Math.hypot(x - 2, z - 6) < 2.4
      || noise(x * 0.33, z * 0.34) < 0.39) continue
    const size = 0.23 + rand() * 0.26
    for (let j = 0; j < 3; j++) {
      leaves.push([x + (rand() - 0.5) * size * 1.9, y + size * (0.48 + rand() * 0.58),
        z + (rand() - 0.5) * size * 1.9, size, size * 0.75, size, angle(), choose(shrubColors)])
    }
  }

  for (let i = 0; i < 11600; i++) {
    const x = (rand() - 0.5) * 43, z = (rand() - 0.5) * 41, y = height(x, z)
    if (y < 0.84 || y > 4.65 || noise(x * 0.24 + 4, z * 0.26) < 0.27 || slope(x, z) > 0.82) continue
    const size = 0.16 + rand() * 0.22
    grass.push([x, y - 0.02, z, size, size, size, angle(),
      choose(['#6e953c', '#8ba849', '#aac05b', '#5d8739', '#3d6d35'])])
    const pondBank = pondDistance(x, z) < 1.32
    if (rand() < (pondBank ? 0.27 : 0.076)) {
      const s = 0.035 + rand() * 0.045
      blooms.push([x, y + size * 0.52, z, s, s * 0.56, s, angle(),
        pondBank ? choose(['#fa7b3d', '#e6533d', '#ffd17a']) : choose(['#ffffe8', '#e9e9ba', '#f4f2cc'])])
    }
  }

  for (let i = 0; i < 680; i++) {
    const x = -9.2 + (rand() - 0.5) * 13, z = 5 + (rand() - 0.5) * 14, y = height(x, z)
    if (pondDistance(x, z) > 1.14 || y < -0.19 || y > 0.68 || noise(x * 0.58, z * 0.49) < 0.42) continue
    const h = 0.36 + rand() * 0.42, a = angle()
    reeds.push([x, y + h * 0.5, z, 0.027, h, 0.027, a, '#64833b'])
    reedHeads.push([x, y + h, z, 0.046, h * 0.29, 0.046, a, '#825636'])
    grass.push([x, y, z, 0.50, h, 0.50, a, '#698f46'])
  }

  for (let i = 0; i < 950; i++) {
    const x = (rand() - 0.5) * 48, z = (rand() - 0.5) * 45, y = height(x, z)
    if (y < -0.92 || y > 1.15 || pondDistance(x, z) < 0.87) continue
    const cluster = noise(x * 0.32 + 3, z * 0.31)
    if (y < -0.20 && cluster > 0.55 && rand() < 0.31) {
      const s = 0.30 + rand() * 0.76
      rocks.push([x, y + s * 0.64, z, s, s * 0.73, s * 0.76, angle(),
        choose(['#46565b', '#596b6c', '#676a66', '#424e54']), rand() - 0.5])
    } else if (y > 0.12 && rand() < 0.62) {
      const s = 0.07 + rand() ** 2 * 0.32
      pebbles.push([x, y + s * 0.22, z, s, s * 0.6, s * 0.78, angle(),
        choose(['#a98f6a', '#c6b18f', '#8f8b70', '#d1c2a5'])])
    }
  }

  const batches = [
    batch(new THREE.CylinderGeometry(0.69, 1, 1, 6), trunks, true),
    batch(new THREE.IcosahedronGeometry(1, 1), leaves, true, 0.055),
    batch(blades(), grass, false, 0.23),
    batch(new THREE.IcosahedronGeometry(1, 0), blooms),
    batch(new THREE.CylinderGeometry(0.7, 1, 1, 4), reeds),
    batch(new THREE.CylinderGeometry(0.82, 1, 1, 5), reedHeads),
    batch(new THREE.DodecahedronGeometry(1, 0), rocks, true),
    batch(new THREE.IcosahedronGeometry(1, 1), pebbles),
  ]
  group.add(...batches.map(({ mesh }) => mesh))

  const flutterShape = new THREE.Shape()
  flutterShape.moveTo(0, 0)
  flutterShape.quadraticCurveTo(0.25, 0.25, 0.25, 0.08)
  flutterShape.quadraticCurveTo(0.21, 0.01, 0.14, -0.016)
  flutterShape.quadraticCurveTo(0.21, -0.17, 0, -0.09)
  flutterShape.closePath()
  const wings = new THREE.ShapeGeometry(flutterShape)
  const butterflies = [[-5.2, 7.2], [-10.0, 10.3], [3.1, 5.0], [8.2, 1.0], [5.8, 10.8]].map(([x, z], i) => {
    const body = new THREE.Group()
    const material = new THREE.MeshBasicMaterial({ color: ['#ffcb52', '#fff2cf', '#ffa05d', '#fcf1c6', '#ffce63'][i], side: THREE.DoubleSide })
    const left = new THREE.Mesh(wings, material), right = new THREE.Mesh(wings, material)
    right.scale.x = -1
    body.add(left, right)
    group.add(body)
    return { body, left, right, x, z }
  })

  return {
    group, obstacles,
    update(time: number) {
      for (const { clock } of batches) clock.value = time
      butterflies.forEach(({ body, left, right, x, z }, i) => {
        const phase = time * (0.68 + i * 0.10) + i * 2.1
        const px = x + Math.cos(phase) * 1.18, pz = z + Math.sin(phase * 1.4) * 0.84
        body.position.set(px, Math.max(0, height(px, pz)) + 0.80 + 0.34 * Math.sin(phase * 2.6), pz)
        body.rotation.set(-1.05, phase, 0, 'YXZ')
        left.rotation.y = -(right.rotation.y = Math.sin(time * 21 + i) * 0.88)
      })
    },
  }
}
