/** Rounds a coordinate for the file: two decimals are below a pixel at any export scale. */
const n = (v: number): number => Math.round(v * 100) / 100

const escape = (s: string): string => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;')

type Matrix = [number, number, number, number, number, number]

interface State {
  matrix: Matrix
  fillStyle: string
  strokeStyle: string
  lineWidth: number
  lineCap: string
  lineJoin: string
  dash: number[]
  globalAlpha: number
  font: string
  textAlign: string
  textBaseline: string
  /** Groups a clip opened since this state was saved, closed by restore. */
  groups: number
}

const BASELINE: Record<string, string> = { middle: 'central', top: 'text-before-edge', hanging: 'hanging', bottom: 'text-after-edge', ideographic: 'ideographic' }
const ANCHOR: Record<string, string> = { center: 'middle', right: 'end', end: 'end' }

/**
 * The part of a canvas 2D context the item types draw with, writing SVG elements instead of pixels (spec Q6): every
 * type's `draw` becomes its SVG export as is, so text breaks where the canvas breaks it, and a new type exports with
 * no work. Shadows are left out; paths keep the transform they were made under.
 */
export class SvgContext {
  private state: State = {
    matrix: [1, 0, 0, 1, 0, 0], fillStyle: '#000', strokeStyle: '#000', lineWidth: 1, lineCap: 'butt', lineJoin: 'miter',
    dash: [], globalAlpha: 1, font: '10px sans-serif', textAlign: 'start', textBaseline: 'alphabetic', groups: 0,
  }
  private readonly stack: State[] = []
  private readonly parts: string[] = []
  private readonly defs: string[] = []
  private path = ''
  private pathMatrix: Matrix = [1, 0, 0, 1, 0, 0]
  private last: [number, number] | null = null
  private clips = 0
  private readonly imageUrl: (image: CanvasImageSource) => string

  // Accepted and ignored: an SVG export has no shadows.
  shadowColor = ''
  shadowBlur = 0
  shadowOffsetX = 0
  shadowOffsetY = 0

  constructor(imageUrl: (image: CanvasImageSource) => string) {
    this.imageUrl = imageUrl
  }

  get fillStyle() { return this.state.fillStyle }
  set fillStyle(v: string) { this.state.fillStyle = v }
  get strokeStyle() { return this.state.strokeStyle }
  set strokeStyle(v: string) { this.state.strokeStyle = v }
  get lineWidth() { return this.state.lineWidth }
  set lineWidth(v: number) { this.state.lineWidth = v }
  get lineCap() { return this.state.lineCap }
  set lineCap(v: string) { this.state.lineCap = v }
  get lineJoin() { return this.state.lineJoin }
  set lineJoin(v: string) { this.state.lineJoin = v }
  get globalAlpha() { return this.state.globalAlpha }
  set globalAlpha(v: number) { this.state.globalAlpha = v }
  get font() { return this.state.font }
  set font(v: string) { this.state.font = v }
  get textAlign() { return this.state.textAlign }
  set textAlign(v: string) { this.state.textAlign = v }
  get textBaseline() { return this.state.textBaseline }
  set textBaseline(v: string) { this.state.textBaseline = v }

  setLineDash(dash: number[]): void { this.state.dash = [...dash] }
  getLineDash(): number[] { return this.state.dash }

  save(): void {
    this.stack.push(this.state)
    this.state = { ...this.state, matrix: [...this.state.matrix] as Matrix, groups: 0 }
  }

  restore(): void {
    for (let i = 0; i < this.state.groups; i++) this.parts.push('</g>')
    this.state = this.stack.pop() ?? this.state
  }

  setTransform(a: number, b: number, c: number, d: number, e: number, f: number): void {
    this.state.matrix = [a, b, c, d, e, f]
  }

  transform(a: number, b: number, c: number, d: number, e: number, f: number): void {
    const [A, B, C, D, E, F] = this.state.matrix
    this.state.matrix = [A * a + C * b, B * a + D * b, A * c + C * d, B * c + D * d, A * e + C * f + E, B * e + D * f + F]
  }

  translate(x: number, y: number): void { this.transform(1, 0, 0, 1, x, y) }
  scale(x: number, y: number): void { this.transform(x, 0, 0, y, 0, 0) }
  rotate(angle: number): void {
    const cos = Math.cos(angle)
    const sin = Math.sin(angle)
    this.transform(cos, sin, -sin, cos, 0, 0)
  }

  beginPath(): void {
    this.path = ''
    this.last = null
    this.pathMatrix = [...this.state.matrix] as Matrix
  }

  moveTo(x: number, y: number): void {
    this.path += `M${n(x)} ${n(y)}`
    this.last = [x, y]
  }

  lineTo(x: number, y: number): void {
    if (!this.last) return this.moveTo(x, y)
    this.path += `L${n(x)} ${n(y)}`
    this.last = [x, y]
  }

  quadraticCurveTo(cx: number, cy: number, x: number, y: number): void {
    this.path += `Q${n(cx)} ${n(cy)} ${n(x)} ${n(y)}`
    this.last = [x, y]
  }

  bezierCurveTo(c1x: number, c1y: number, c2x: number, c2y: number, x: number, y: number): void {
    this.path += `C${n(c1x)} ${n(c1y)} ${n(c2x)} ${n(c2y)} ${n(x)} ${n(y)}`
    this.last = [x, y]
  }

  /** Adds SVG path data as it is, in the current transform (an icon's paths, W4). */
  pathData(d: string): void {
    this.path += d
  }

  closePath(): void {
    this.path += 'Z'
  }

  rect(x: number, y: number, w: number, h: number): void {
    this.path += `M${n(x)} ${n(y)}h${n(w)}v${n(h)}h${n(-w)}Z`
    this.last = [x, y]
  }

  roundRect(x: number, y: number, w: number, h: number, radii: number | number[] = 0): void {
    const r = Math.min(Array.isArray(radii) ? radii[0] ?? 0 : radii, w / 2, h / 2)
    this.moveTo(x + r, y)
    this.lineTo(x + w - r, y)
    this.arc(x + w - r, y + r, r, -Math.PI / 2, 0)
    this.lineTo(x + w, y + h - r)
    this.arc(x + w - r, y + h - r, r, 0, Math.PI / 2)
    this.lineTo(x + r, y + h)
    this.arc(x + r, y + h - r, r, Math.PI / 2, Math.PI)
    this.lineTo(x, y + r)
    this.arc(x + r, y + r, r, Math.PI, Math.PI * 1.5)
    this.closePath()
  }

  arc(x: number, y: number, r: number, start: number, end: number, ccw = false): void {
    this.ellipse(x, y, r, r, 0, start, end, ccw)
  }

  ellipse(cx: number, cy: number, rx: number, ry: number, rotation: number, start: number, end: number, ccw = false): void {
    const at = (a: number): [number, number] => [
      cx + rx * Math.cos(a) * Math.cos(rotation) - ry * Math.sin(a) * Math.sin(rotation),
      cy + rx * Math.cos(a) * Math.sin(rotation) + ry * Math.sin(a) * Math.cos(rotation),
    ]
    const full = Math.abs(end - start) >= Math.PI * 2
    const turn = Math.PI * 2
    let sweep = full ? turn : ccw ? -(((start - end) % turn) + turn) % turn : (((end - start) % turn) + turn) % turn
    if (full && ccw) sweep = -turn
    const [x0, y0] = at(start)
    this.lineTo(x0, y0)
    const deg = n((rotation * 180) / Math.PI)
    const arcTo = (to: number, delta: number) => {
      const [x, y] = at(to)
      this.path += `A${n(rx)} ${n(ry)} ${deg} ${Math.abs(delta) > Math.PI ? 1 : 0} ${delta > 0 ? 1 : 0} ${n(x)} ${n(y)}`
      this.last = [x, y]
    }
    // An SVG arc cannot draw a whole turn: two halves.
    if (full) {
      arcTo(start + sweep / 2, sweep / 2)
      arcTo(start + sweep, sweep / 2)
    } else if (sweep) arcTo(start + sweep, sweep)
  }

  fill(): void {
    if (this.path) this.parts.push(`<path d="${this.path}" fill="${escape(this.state.fillStyle)}"${this.alpha()}${this.matrixOf(this.pathMatrix)}/>`)
  }

  stroke(): void {
    if (this.path) this.parts.push(`<path d="${this.path}" fill="none"${this.strokeAttrs()}${this.matrixOf(this.pathMatrix)}/>`)
  }

  clip(): void {
    const id = `clip${++this.clips}`
    this.defs.push(`<clipPath id="${id}"><path d="${this.path}"${this.matrixOf(this.pathMatrix)}/></clipPath>`)
    this.parts.push(`<g clip-path="url(#${id})">`)
    this.state.groups++
  }

  fillRect(x: number, y: number, w: number, h: number): void {
    this.parts.push(`<rect x="${n(x)}" y="${n(y)}" width="${n(w)}" height="${n(h)}" fill="${escape(this.state.fillStyle)}"${this.alpha()}${this.matrixOf()}/>`)
  }

  strokeRect(x: number, y: number, w: number, h: number): void {
    this.parts.push(`<rect x="${n(x)}" y="${n(y)}" width="${n(w)}" height="${n(h)}" fill="none"${this.strokeAttrs()}${this.matrixOf()}/>`)
  }

  clearRect(): void {}

  fillText(text: string, x: number, y: number): void {
    const s = this.state
    const anchor = ANCHOR[s.textAlign] ? ` text-anchor="${ANCHOR[s.textAlign]}"` : ''
    const baseline = BASELINE[s.textBaseline] ? ` dominant-baseline="${BASELINE[s.textBaseline]}"` : ''
    this.parts.push(
      `<text x="${n(x)}" y="${n(y)}" style="font: ${escape(s.font)}; white-space: pre" fill="${escape(s.fillStyle)}"${anchor}${baseline}${this.alpha()}${this.matrixOf()}>${escape(text)}</text>`,
    )
  }

  drawImage(image: CanvasImageSource, x: number, y: number, w: number, h: number): void {
    this.parts.push(
      `<image href="${this.imageUrl(image)}" x="${n(x)}" y="${n(y)}" width="${n(w)}" height="${n(h)}" preserveAspectRatio="none"${this.alpha()}${this.matrixOf()}/>`,
    )
  }

  /** The document, `width` by `height` units, everything drawn so far in it. */
  toSvg(width: number, height: number): string {
    const defs = this.defs.length ? `<defs>${this.defs.join('')}</defs>` : ''
    return `<svg xmlns="http://www.w3.org/2000/svg" width="${n(width)}" height="${n(height)}" viewBox="0 0 ${n(width)} ${n(height)}">${defs}${this.parts.join('\n')}</svg>`
  }

  private alpha(): string {
    return this.state.globalAlpha < 1 ? ` opacity="${n(this.state.globalAlpha)}"` : ''
  }

  private strokeAttrs(): string {
    const s = this.state
    const dash = s.dash.length ? ` stroke-dasharray="${s.dash.map(n).join(' ')}"` : ''
    return ` stroke="${escape(s.strokeStyle)}" stroke-width="${n(s.lineWidth)}" stroke-linecap="${s.lineCap}" stroke-linejoin="${s.lineJoin}"${dash}${this.alpha()}`
  }

  private matrixOf(m: Matrix = this.state.matrix): string {
    return m[0] === 1 && m[1] === 0 && m[2] === 0 && m[3] === 1 && m[4] === 0 && m[5] === 0 ? '' : ` transform="matrix(${m.map((v) => +v.toFixed(4)).join(' ')})"`
  }
}
