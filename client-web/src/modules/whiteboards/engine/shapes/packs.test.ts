import { describe, expect, it } from 'vitest'
import { registerBuiltins } from '../builtins'
import { shapeOf } from '../registry'

interface PackFile {
  key: string
  items: { kind: string; key: string; data: Record<string, unknown> }[]
}

// The backend's system packs, as the code ships them.
const files = import.meta.glob<PackFile>(
  '../../../../../../backend/src/Modules/Whiteboards/Pottmayer.Pandora.Modules.Whiteboards.Application/SystemPacks/*.json',
  { eager: true, import: 'default' },
)
const shapes = Object.values(files).flatMap((pack) =>
  pack.items.filter((i) => i.kind === 'shape').map((i) => ({ name: `${pack.key}.${i.key}`, data: i.data })),
)

describe('system pack shapes', () => {
  registerBuiltins()

  it.each(shapes)('$name is drawn by the web with the size and colors the pack gives', ({ name, data }) => {
    const shape = shapeOf(name)
    expect(shape, name).toBeDefined()
    // The basic shapes leave it out and take the catalog's.
    if (shape!.defaultSize) expect(shape!.defaultSize).toEqual({ w: data.w, h: data.h })
    expect(shape!.style?.fill).toBe(data.fill)
    expect(shape!.style?.stroke).toBe(data.stroke)
  })
})
