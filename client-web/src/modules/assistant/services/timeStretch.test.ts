import { describe, expect, it } from 'vitest'
import { TimeStretcher } from './timeStretch'

const RATE = 24_000

/** Two seconds of a 220 Hz tone. */
function tone(seconds = 2): Float32Array {
  return Float32Array.from({ length: RATE * seconds }, (_, i) => 0.5 * Math.sin((2 * Math.PI * 220 * i) / RATE))
}

function stretch(input: Float32Array, speed: number): Float32Array {
  const stretcher = new TimeStretcher()
  stretcher.speed = speed
  stretcher.push(input)
  stretcher.end()
  return stretcher.pull(Number.MAX_SAFE_INTEGER)
}

/** Upward zero crossings per second: the tone's frequency. */
function frequency(samples: Float32Array): number {
  const middle = samples.slice(Math.floor(samples.length * 0.2), Math.floor(samples.length * 0.8))
  let crossings = 0
  for (let i = 1; i < middle.length; i++) if (middle[i - 1] < 0 && middle[i] >= 0) crossings++
  return crossings / (middle.length / RATE)
}

describe('TimeStretcher', () => {
  it('gives the input back at speed 1, past the first half frame', () => {
    const input = tone()
    const output = stretch(input, 1)

    for (let i = 480; i < input.length - 960; i += 97) expect(output[i]).toBeCloseTo(input[i], 5)
  })

  it.each([0.5, 1.5, 2])('changes the length by %s and keeps the pitch', (speed) => {
    const input = tone()
    const output = stretch(input, speed)

    expect(output.length / input.length).toBeCloseTo(1 / speed, 1)
    expect(frequency(output)).toBeGreaterThan(210)
    expect(frequency(output)).toBeLessThan(230)
  })

  it('waits for more input before it has enough, then finishes on end', () => {
    const stretcher = new TimeStretcher()
    stretcher.push(new Float32Array(500))

    expect(stretcher.pull(10_000).length).toBe(0)
    stretcher.end()
    stretcher.pull(10_000)
    expect(stretcher.done).toBe(true)
  })
})
