import { height, slope } from './land.ts'

export interface Point { x: number; z: number }
export interface Obstacle extends Point { radius: number }
export const spawn: Point = { x: 2, z: 6 }

const step = 0.50
const extent = 24
const width = extent * 2 / step + 1
const gridSize = width * width
const distance = (a: Point, b: Point) => Math.hypot(a.x - b.x, a.z - b.z)
const pointAt = (id: number): Point => ({ x: id % width * step - extent, z: Math.floor(id / width) * step - extent })

export function createNavigation(obstacles: Obstacle[]) {
  const canStand = ({ x, z }: Point) => Math.abs(x) <= extent && Math.abs(z) <= extent
    && height(x, z) >= 0.09 && slope(x, z) < 0.93
    && !obstacles.some(o => (x - o.x) ** 2 + (z - o.z) ** 2 < (o.radius + 0.22) ** 2)
  const cells = Array.from({ length: gridSize }, (_, id) => pointAt(id))
  const open = Uint8Array.from(cells, cell => Number(canStand(cell)))

  function canCross(a: Point, b: Point) {
    const samples = Math.ceil(distance(a, b) / 0.16)
    for (let i = 1; i <= samples; i++) {
      const t = i / samples
      if (!canStand({ x: a.x + (b.x - a.x) * t, z: a.z + (b.z - a.z) * t })) return false
    }
    return true
  }

  const edges = cells.map((p, id) => {
    if (!open[id]) return []
    const adjacent: number[] = []
    for (let dz = -1; dz <= 1; dz++) {
      for (let dx = -1; dx <= 1; dx++) {
        const next = id + dx + dz * width
        if (next !== id && open[next] && distance(p, cells[next]) < 0.72 && canCross(p, cells[next])) adjacent.push(next)
      }
    }
    return adjacent
  })

  function nearby(p: Point, connect: boolean) {
    const x = Math.round((p.x + extent) / step), z = Math.round((p.z + extent) / step)
    let best = -1, nearest = 0.94
    for (let dz = -2; dz <= 2; dz++) {
      for (let dx = -2; dx <= 2; dx++) {
        const row = z + dz, col = x + dx
        if (row < 0 || row >= width || col < 0 || col >= width) continue
        const id = row * width + col
        const d = distance(p, cells[id])
        if (edges[id].length && d < nearest && (!connect || canCross(p, cells[id]))) {
          best = id
          nearest = d
        }
      }
    }
    return best
  }

  function route(from: Point, to: Point): Point[] {
    if (distance(from, to) < 0.05) return []
    if (canStand(to) && canCross(from, to)) return [to]
    const start = nearby(from, true), end = nearby(to, false)
    if (start < 0 || end < 0) return []
    const cost = new Float32Array(gridSize).fill(Infinity)
    const cameFrom = new Int32Array(gridSize).fill(-1)
    const queue = new Set([start])
    cost[start] = 0
    while (queue.size) {
      let current = -1, lowest = Infinity
      for (const id of queue) {
        const score = cost[id] + distance(cells[id], cells[end])
        if (score < lowest) { current = id; lowest = score }
      }
      if (current === end) {
        const path: Point[] = []
        for (let id = end; id !== -1; id = cameFrom[id]) path.push(cells[id])
        path.reverse()
        if (canCross(cells[end], to)) path.push(to)
        const result: Point[] = []
        let p = from
        for (let i = 0; i < path.length;) {
          let j = path.length - 1
          while (j > i && !canCross(p, path[j])) j--
          p = path[j]
          result.push(p)
          i = j + 1
        }
        return result
      }
      queue.delete(current)
      for (const id of edges[current]) {
        const next = cost[current] + distance(cells[current], cells[id])
        if (next + 0.00001 >= cost[id]) continue
        cost[id] = next
        cameFrom[id] = current
        queue.add(id)
      }
    }
    return []
  }

  return { canStand, canCross, route }
}
