const FRAME = 960 // 40 ms at 24 kHz
const HOP = FRAME / 2 // output step: Hann windows at half overlap add up to 1
const TOLERANCE = 240 // how far (10 ms) a frame may shift to line up with the one before
const WINDOW = Float32Array.from({ length: FRAME }, (_, i) => 0.5 - 0.5 * Math.cos((2 * Math.PI * i) / FRAME))

/**
 * Time stretch for a stream of mono samples (WSOLA): plays it faster or slower without changing the pitch.
 * Each output frame is read from about where the speed says the input should be, nudged by up to
 * TOLERANCE samples to the spot that best continues the frame before, and overlap-added with a Hann window.
 * At speed 1 it gives the input back. `speed` may change between pulls.
 */
export class TimeStretcher {
  speed = 1
  private input = new Float32Array(0)
  private base = 0 // absolute index of input[0]
  private position = 0 // absolute input position of the next frame
  private previous = -1 // absolute start of the frame before
  private readonly overlap = new Float32Array(FRAME)
  private ended = false
  private flushed = false

  push(samples: Float32Array): void {
    const grown = new Float32Array(this.input.length + samples.length)
    grown.set(this.input)
    grown.set(samples, this.input.length)
    this.input = grown
  }

  /** No more input: the last frames can ring out. */
  end(): void {
    this.ended = true
  }

  /** Whether everything pushed has been pulled. */
  get done(): boolean {
    return this.flushed
  }

  /** About `max` stretched samples at most, as many as the input so far allows. */
  pull(max: number): Float32Array<ArrayBuffer> {
    const parts: Float32Array[] = []
    let produced = 0
    while (produced < max && !this.flushed) {
      const available = this.base + this.input.length
      const start = Math.floor(this.position)
      const natural = this.previous < 0 ? start : this.previous + HOP
      if (Math.max(start + TOLERANCE, natural) + FRAME > available && !this.ended) break
      if (start >= available) {
        parts.push(this.overlap.slice(0, FRAME - HOP))
        this.flushed = true
        break
      }

      const chosen = this.previous < 0 || (this.speed === 1 && start === natural) ? start : this.best(start, natural)
      for (let i = 0; i < FRAME; i++) this.overlap[i] += WINDOW[i] * this.at(chosen + i)
      parts.push(this.overlap.slice(0, HOP))
      produced += HOP
      this.overlap.copyWithin(0, HOP)
      this.overlap.fill(0, FRAME - HOP)
      this.previous = chosen
      this.position += HOP * this.speed
      this.trim()
    }

    const out = new Float32Array(parts.reduce((n, p) => n + p.length, 0))
    let offset = 0
    for (const p of parts) {
      out.set(p, offset)
      offset += p.length
    }
    return out
  }

  private at(index: number): number {
    const i = index - this.base
    return i >= 0 && i < this.input.length ? this.input[i] : 0
  }

  /** The start within TOLERANCE of `start` whose frame most resembles the one that would follow the last. */
  private best(start: number, natural: number): number {
    let best = start
    let score = -Infinity
    for (let d = -TOLERANCE; d <= TOLERANCE; d += 2) {
      const candidate = start + d
      if (candidate < this.base) continue
      let dot = 0
      let energy = 1e-9
      for (let i = 0; i < FRAME; i += 4) {
        const x = this.at(candidate + i)
        dot += x * this.at(natural + i)
        energy += x * x
      }
      const similarity = dot / Math.sqrt(energy) // normalised, so a louder frame does not win by volume
      if (similarity > score) {
        score = similarity
        best = candidate
      }
    }
    return best
  }

  /** Drops input no frame can reach any more, in big steps so it is not copied every pull. */
  private trim(): void {
    const keep = Math.min(this.previous + HOP, Math.floor(this.position) - TOLERANCE)
    if (keep - this.base > 48_000) {
      this.input = this.input.slice(keep - this.base)
      this.base = keep
    }
  }
}
