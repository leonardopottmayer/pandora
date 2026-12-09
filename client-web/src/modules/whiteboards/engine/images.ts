/** A decoded image the canvas draws. */
export interface Bitmap {
  width: number
  height: number
  close?(): void
}

export type ImageSize = 'preview' | 'original'

/** The longest side of an image's preview, in pixels (spec Q5 D3). */
export const PREVIEW_SIDE = 1024

interface Entry {
  bitmap: Bitmap | null
  failed: boolean
}

/**
 * The decoded images of a board (spec Q5): asks the host once per id and size, redraws when one arrives, picks the
 * preview or the original by the size on screen, and drops the least recently drawn beyond its budget.
 */
export class ImageCache {
  private readonly entries = new Map<string, Entry>()
  private bytes = 0
  private readonly load: (id: string, size: ImageSize) => Promise<Bitmap>
  private readonly onLoad: () => void
  // ponytail: a fixed budget measured as width × height × 4; per-device memory hints if boards outgrow it.
  private readonly budget: number

  constructor(load: (id: string, size: ImageSize) => Promise<Bitmap>, onLoad: () => void, budget = 256 * 1024 * 1024) {
    this.load = load
    this.onLoad = onLoad
    this.budget = budget
  }

  /**
   * The bitmap to draw an image `onScreen` pixels long: the original when bigger than the preview, else the preview;
   * the other one while the wanted one loads. Null while nothing is loaded, `'broken'` when the image cannot load.
   */
  get(id: string, onScreen: number): Bitmap | null | 'broken' {
    const want: ImageSize = onScreen > PREVIEW_SIDE ? 'original' : 'preview'
    const wanted = this.touch(`${id}:${want}`) ?? this.request(id, want)
    if (wanted.bitmap) return wanted.bitmap
    const other = this.touch(`${id}:${want === 'original' ? 'preview' : 'original'}`)
    if (other?.bitmap) return other.bitmap
    return wanted.failed ? 'broken' : null
  }

  get usedBytes(): number {
    return this.bytes
  }

  clear(): void {
    for (const entry of this.entries.values()) entry.bitmap?.close?.()
    this.entries.clear()
    this.bytes = 0
  }

  /** The entry, moved to the most recently used end. */
  private touch(key: string): Entry | undefined {
    const entry = this.entries.get(key)
    if (entry) {
      this.entries.delete(key)
      this.entries.set(key, entry)
    }
    return entry
  }

  private request(id: string, size: ImageSize): Entry {
    const key = `${id}:${size}`
    const entry: Entry = { bitmap: null, failed: false }
    this.entries.set(key, entry)
    this.load(id, size).then(
      (bitmap) => {
        if (this.entries.get(key) !== entry) return bitmap.close?.()
        entry.bitmap = bitmap
        this.bytes += bitmap.width * bitmap.height * 4
        this.evict(key)
        this.onLoad()
      },
      () => {
        entry.failed = true
        this.onLoad()
      },
    )
    return entry
  }

  private evict(keep: string) {
    for (const [key, entry] of this.entries) {
      if (this.bytes <= this.budget) return
      if (key === keep || !entry.bitmap) continue
      this.bytes -= entry.bitmap.width * entry.bitmap.height * 4
      entry.bitmap.close?.()
      this.entries.delete(key)
    }
  }
}
