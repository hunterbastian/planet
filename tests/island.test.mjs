import { strict as assert } from 'node:assert'
import { describe, it } from 'node:test'
import { height, random, slope } from '../src/land.ts'
import { createNavigation, spawn } from '../src/navigation.ts'

describe('island terrain', () => {
  it('has deterministic variation and a compact dry footprint', () => {
    const a = random(12), b = random(12)
    assert.deepEqual([a(), a(), a()], [b(), b(), b()])
    const dry = []
    for (let z = -28; z <= 28; z++) {
      for (let x = -28; x <= 28; x++) if (height(x, z) > 0) dry.push({ x, z })
    }
    assert.ok(dry.length > 800)
    for (const axis of ['x', 'z']) {
      const coordinates = dry.map(point => point[axis])
      assert.ok(Math.max(...coordinates) - Math.min(...coordinates) <= 46)
    }
    assert.ok(height(-4.3, -13.4) > 10)
    assert.ok(height(-11, 5) < 0)
    assert.ok(height(spawn.x, spawn.z) > 1)
  })
})

describe('explorer navigation', () => {
  const navigation = createNavigation([])

  it('walks directly across an open meadow', () => {
    const target = { x: 4, z: 8 }
    assert.deepEqual(navigation.route(spawn, target), [target])
  })

  it('finds a dry route around the pond from one bank to the other', () => {
    const westBank = { x: -16, z: 5 }
    assert.ok(navigation.canStand(westBank))
    assert.equal(navigation.canCross(spawn, westBank), false)
    const route = navigation.route(spawn, westBank)
    assert.ok(route.length > 1)
    assert.deepEqual(route.at(-1), westBank)
    assert.ok(route.every((point, i) => navigation.canCross(route[i - 1] ?? spawn, point)))
  })

  it('does not move for an empty route or unreachable destination', () => {
    assert.deepEqual(navigation.route(spawn, spawn), [])
    assert.deepEqual(navigation.route(spawn, { x: 25, z: 25 }), [])
    assert.deepEqual(navigation.route(spawn, { x: -9.5, z: 5 }), [])
  })

  it('blocks steep cliffs and routes around a tree trunk', () => {
    const cliff = { x: -4, z: -9 }
    assert.ok(slope(cliff.x, cliff.z) >= 0.93)
    assert.equal(navigation.canStand(cliff), false)
    const tree = { x: 3, z: 7, radius: 0.3 }
    const shaded = createNavigation([tree])
    const target = { x: 4, z: 8 }
    assert.equal(shaded.canStand(tree), false)
    assert.equal(shaded.canCross(spawn, target), false)
    const route = shaded.route(spawn, target)
    assert.ok(route.length > 1)
    assert.deepEqual(route.at(-1), target)
    assert.ok(route.every((point, i) => shaded.canCross(route[i - 1] ?? spawn, point)))
  })
})
