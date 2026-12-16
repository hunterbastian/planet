import * as THREE from 'three'
import { height, noise, slope, smooth, terrainSegments, terrainSize } from './land.ts'

export function createIsland() {
  const geometry = new THREE.PlaneGeometry(terrainSize, terrainSize, terrainSegments, terrainSegments)
  geometry.rotateX(-Math.PI / 2)
  const vertices = geometry.attributes.position
  const colors = new Float32Array(vertices.count * 3)
  const depth = new Uint8Array(vertices.count)
  const sand = new THREE.Color('#e8ca8a')
  const seabed = new THREE.Color('#679f92')
  const grass = new THREE.Color('#57813a')
  const brightGrass = new THREE.Color('#99b950')
  const rock = new THREE.Color('#41454e')
  const litRock = new THREE.Color('#7d7a75')
  const stone = new THREE.Color(), color = new THREE.Color()
  const width = terrainSegments + 1

  for (let i = 0; i < vertices.count; i++) {
    const x = vertices.getX(i), z = vertices.getZ(i), y = height(x, z)
    const detail = noise(x * 1.5, z * 1.5)
    const patch = noise(x * 0.22, z * 0.19)
    const grassy = smooth(0.45, 1.35, y + (detail - 0.5) * 0.28)
    const rocky = smooth(4.1, 7.0, y + (patch - 0.5) * 1.6)
      + (1 - smooth(4.1, 7.0, y)) * smooth(0.8, 1.5, slope(x, z)) * smooth(2.4, 4.5, y) * 0.75
    const stratum = 0.5 + 0.5 * Math.sin(y * 3.9 + x * 0.57 + z * 0.39 + patch * 3.2)
    color.copy(grass).lerp(brightGrass, Math.min(1, 0.12 + patch * 0.85 + detail * 0.12))
    stone.copy(rock).lerp(litRock, detail * 0.39 + stratum * 0.36)
    color.lerp(sand, 1 - grassy).lerp(stone, Math.min(1, rocky))
      .lerp(seabed, smooth(0.05, 3, -y)).multiplyScalar(0.88 + detail * 0.22)
    color.toArray(colors, i * 3)
    vertices.setY(i, y)
    const row = Math.floor(i / width)
    depth[(width - 1 - row) * width + (i % width)] = Math.round(255 * THREE.MathUtils.clamp((y + 4.2) / 8.4, 0, 1))
  }

  geometry.setAttribute('color', new THREE.BufferAttribute(colors, 3))
  geometry.computeVertexNormals()
  const mesh = new THREE.Mesh(geometry, new THREE.MeshLambertMaterial({ vertexColors: true }))
  mesh.castShadow = mesh.receiveShadow = true
  const depthMap = new THREE.DataTexture(depth, width, width, THREE.RedFormat)
  depthMap.magFilter = depthMap.minFilter = THREE.LinearFilter
  depthMap.needsUpdate = true
  return { mesh, depthMap }
}
