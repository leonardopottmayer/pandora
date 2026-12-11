import { useQueries, useQuery } from '@tanstack/react-query'
import { registerBuiltins } from '../engine/builtins'
import { shapeOf } from '../engine/registry'
import type { PackDto } from '../models'
import { listPackItems, listPacks } from '../services/whiteboards.service'
import { whiteboardKeys } from './queryKeys'

/** A shape the user can place: its name on the board, its label and its pack's size and colors. */
export interface CatalogShape {
  name: string
  label: string
  size: { w: number; h: number }
  style: { fill?: string; stroke?: string }
}

export interface CatalogPack {
  pack: PackDto
  shapes: CatalogShape[]
}

const str = (value: unknown) => (typeof value === 'string' ? value : undefined)
const num = (value: unknown) => (typeof value === 'number' && value > 0 ? value : undefined)

/**
 * The shapes of every pack the user has, the basic ones first: only those whose geometry this web draws. A pack's items
 * stay cached until its revision changes.
 */
export function useShapeCatalog(enabled = true) {
  registerBuiltins()
  const packs = useQuery({ queryKey: whiteboardKeys.packs(), queryFn: listPacks, enabled, staleTime: 5 * 60_000 })
  const items = useQueries({
    queries: (packs.data ?? []).map((pack) => ({
      queryKey: whiteboardKeys.packItems(pack.id, pack.revision),
      queryFn: () => listPackItems(pack.id),
      staleTime: Infinity,
      enabled,
    })),
  })
  const catalog: CatalogPack[] = (packs.data ?? []).flatMap((pack, i) => {
    const shapes = (items[i]?.data ?? [])
      .filter((item) => item.kind === 'shape' && shapeOf(`${pack.key}.${item.key}`))
      .map((item) => {
        const name = `${pack.key}.${item.key}`
        const fallback = shapeOf(name)!.defaultSize ?? { w: 160, h: 100 }
        return {
          name,
          label: item.name,
          size: { w: num(item.data.w) ?? fallback.w, h: num(item.data.h) ?? fallback.h },
          style: { fill: str(item.data.fill), stroke: str(item.data.stroke) },
        }
      })
    return shapes.length ? [{ pack, shapes }] : []
  })
  catalog.sort((a, b) => Number(b.pack.key === 'basic') - Number(a.pack.key === 'basic'))
  return { catalog, loading: packs.isLoading || items.some((q) => q.isLoading), failed: packs.isError }
}
