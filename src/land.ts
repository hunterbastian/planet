export const terrainSize = 56
export const terrainSegments = 192
const peaks = [
  [-11.5, -10, 7.1, 6.6, 7.8], [-4.3, -13.4, 6.6, 6.8, 11.4],
  [2.0, -12.6, 8.2, 6.7, 8.8], [9.2, -9.8, 7.5, 6.5, 7.0],
]

export function random(seed: number) {
  return () => {
    seed = (seed + 0x6d2b79f5) | 0
    let n = Math.imul(seed ^ (seed >>> 15), 1 | seed)
    n ^= n + Math.imul(n ^ (n >>> 7), 61 | n)
    return ((n ^ (n >>> 14)) >>> 0) / 4294967296
  }
}

export function smooth(a: number, b: number, v: number) {
  const t = Math.max(0, Math.min(1, (v - a) / (b - a)))
  return t * t * (3 - 2 * t)
}

function hash(x: number, z: number) {
  let n = Math.imul(x + 223, 374761393) + Math.imul(z + 987, 668265263)
  n = Math.imul(n ^ (n >>> 13), 1274126177)
  return ((n ^ (n >>> 16)) >>> 0) / 4294967296
}

export function noise(x: number, z: number) {
  const a = Math.floor(x), b = Math.floor(z)
  const u = smooth(0, 1, x - a), v = smooth(0, 1, z - b)
  const low = hash(a, b) * (1 - u) + hash(a + 1, b) * u
  const high = hash(a, b + 1) * (1 - u) + hash(a + 1, b + 1) * u
  return low * (1 - v) + high * v
}

export function pondDistance(x: number, z: number) {
  return Math.hypot((x + 9.2 + 2.2 * Math.sin((z - 2) * 0.44)) / 3.25, (z - 5) / 5.6)
}

export function height(x: number, z: number) {
  const a = Math.atan2(z, x)
  const edge = 1 + 0.095 * Math.sin(3 * a + 0.8) + 0.065 * Math.cos(5 * a - 0.6)
    + 0.026 * Math.sin(9 * a + 1.2)
  const radial = Math.hypot(x / 21, z / 19.3)
  const coast = edge - radial + (noise(x / 4.5, z / 4.5) - 0.5) * 0.085
  const floor = Math.max(-4.1, coast * (coast < 0 ? 13 : 8) - 0.10)
  const rolling = floor < 0 ? floor : Math.min(floor, 2.2) + smooth(0.06, 0.38, coast)
    * (1.65 * noise(x * 0.13 + 4, z * 0.15) + 0.15 * noise(x * 0.6, z * 0.55))
  let ridge = 0
  if (z < -1) {
    for (const [px, pz, rx, rz, top] of peaks) {
      const r = Math.hypot((x - px) / rx, (z - pz) / rz)
      ridge = Math.max(ridge, (1 - smooth(0.01, 1.25, r)) * top)
    }
  }
  const crags = (noise(x * 0.62, z * 0.53) - 0.5) * 3
    + (noise(x * 1.4, z * 1.1) - 0.5) * 1.05
    + (noise(x * 0.26, z * 0.34) - 0.5) * 1.6
  const pond = pondDistance(x, z) + (noise(x * 0.64, z * 0.56) - 0.5) * 0.20
  const basin = -1.42 + 4.9 * smooth(0.24, 1.5, pond)
  return Math.min(rolling + (ridge + crags * smooth(0, 3, ridge)) * smooth(-0.06, 0.23, coast), basin + 20 * smooth(1.35, 1.85, pond))
}

export function slope(x: number, z: number) {
  return Math.hypot(
    height(x + 0.23, z) - height(x - 0.23, z),
    height(x, z + 0.23) - height(x, z - 0.23),
  ) / 0.46
}
