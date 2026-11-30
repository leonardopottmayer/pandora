/**
 * Plays streamed 16-bit mono PCM pieces back to back with the Web Audio API, reporting the loudness (0 to 1)
 * every frame for the orb. `done` resolves once everything queued has played, or on `stop`.
 */
export class PcmPlayer {
  private readonly context = new AudioContext()
  private readonly analyser = this.context.createAnalyser()
  private next = 0
  private playing = 0
  private frame = 0
  private ended = false
  private closed = false
  private resolveDone: () => void = () => {}
  readonly done = new Promise<void>((resolve) => (this.resolveDone = resolve))

  private readonly onLevel?: (level: number) => void

  constructor(onLevel?: (level: number) => void) {
    this.onLevel = onLevel
    this.analyser.fftSize = 256
    this.analyser.connect(this.context.destination)
    // Created after an await, the context may start suspended; the page has had a gesture by now.
    void this.context.resume()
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

  push(pcm: Int16Array, sampleRate: number): void {
    if (this.closed || pcm.length === 0) return
    const buffer = this.context.createBuffer(1, pcm.length, sampleRate)
    const channel = buffer.getChannelData(0)
    for (let i = 0; i < pcm.length; i++) channel[i] = pcm[i] / 32768

    const source = this.context.createBufferSource()
    source.buffer = buffer
    source.connect(this.analyser)
    // A short lead before the first piece, so the next ones arrive before it runs out; then back to back.
    const at = Math.max(this.next, this.context.currentTime + 0.1)
    source.start(at)
    this.next = at + buffer.duration
    this.playing++
    source.onended = () => {
      this.playing--
      this.settle()
    }
  }

  /** No more pieces: `done` resolves once what is queued has played. */
  end(): void {
    this.ended = true
    this.settle()
  }

  stop(): void {
    this.close()
  }

  private settle(): void {
    if (this.ended && this.playing === 0) this.close()
  }

  private close(): void {
    if (this.closed) return
    this.closed = true
    cancelAnimationFrame(this.frame)
    this.onLevel?.(0)
    void this.context.close()
    this.resolveDone()
  }
}
