import { TimeStretcher } from './timeStretch'

/** How far ahead audio is scheduled: little, so a change of speed is heard at once. */
const AHEAD_SECONDS = 0.3

/**
 * Plays streamed 16-bit mono PCM pieces back to back with the Web Audio API, at a speed that keeps the
 * pitch (`speed`, changeable while it plays), reporting the loudness (0 to 1) every frame for the orb.
 * `done` resolves once everything has played, or on `stop`.
 */
export class PcmPlayer {
  private readonly context = new AudioContext()
  private readonly analyser = this.context.createAnalyser()
  private readonly stretcher = new TimeStretcher()
  private readonly onLevel?: (level: number) => void
  private sampleRate = 24_000
  private next = 0
  private playing = 0
  private frame = 0
  private readonly timer: number
  private closed = false
  private resolveDone: () => void = () => {}
  readonly done = new Promise<void>((resolve) => (this.resolveDone = resolve))

  constructor(onLevel?: (level: number) => void, speed = 1) {
    this.onLevel = onLevel
    this.stretcher.speed = speed
    this.analyser.fftSize = 256
    this.analyser.connect(this.context.destination)
    // Created after an await, the context may start suspended; the page has had a gesture by now.
    void this.context.resume()
    this.timer = window.setInterval(() => this.pump(), 40)
    if (onLevel) {
      const samples = new Uint8Array(this.analyser.fftSize)
      const tick = () => {
        this.analyser.getByteTimeDomainData(samples)
        let peak = 0
        for (const s of samples) peak = Math.max(peak, Math.abs(s - 128))
        onLevel(peak / 128)
        this.frame = requestAnimationFrame(tick)
      }
      tick()
    }
  }

  /** Playback speed (0.5 to 2); the pitch stays. Applies from the audio not yet scheduled. */
  set speed(value: number) {
    this.stretcher.speed = value
  }

  push(pcm: Int16Array, sampleRate: number): void {
    if (this.closed || pcm.length === 0) return
    this.sampleRate = sampleRate
    const samples = new Float32Array(pcm.length)
    for (let i = 0; i < pcm.length; i++) samples[i] = pcm[i] / 32768
    this.stretcher.push(samples)
    this.pump()
  }

  /** No more pieces: `done` resolves once what is left has played. */
  end(): void {
    this.stretcher.end()
    this.pump()
  }

  stop(): void {
    this.close()
  }

  private pump(): void {
    if (this.closed) return
    while (this.next - this.context.currentTime < AHEAD_SECONDS) {
      const block = this.stretcher.pull(this.sampleRate / 10)
      if (block.length === 0) break
      this.schedule(block)
    }
    if (this.stretcher.done && this.playing === 0) this.close()
  }

  private schedule(block: Float32Array<ArrayBuffer>): void {
    const buffer = this.context.createBuffer(1, block.length, this.sampleRate)
    buffer.copyToChannel(block, 0)
    const source = this.context.createBufferSource()
    source.buffer = buffer
    source.connect(this.analyser)
    // A short lead before the first block (or after a gap), then back to back.
    const at = Math.max(this.next, this.context.currentTime + 0.1)
    source.start(at)
    this.next = at + buffer.duration
    this.playing++
    source.onended = () => {
      this.playing--
      this.pump()
    }
  }

  private close(): void {
    if (this.closed) return
    this.closed = true
    window.clearInterval(this.timer)
    cancelAnimationFrame(this.frame)
    this.onLevel?.(0)
    void this.context.close()
    this.resolveDone()
  }
}
