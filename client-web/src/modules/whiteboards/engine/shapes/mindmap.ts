import { registerShape, type ShapeDefinition } from '../registry'
import { anchorsAt, inBox, pad, rounded } from './common'

const lib = 'mindmap'

/** The mind map library (spec Q7): a root, topics and subtopics (text over a line). */
export const MINDMAP_SHAPES: ShapeDefinition[] = [
  {
    name: `${lib}.root`,
    library: lib,
    defaultSize: { w: 200, h: 90 },
    style: { fill: 'blue' },
    child: `${lib}.topic`,
    ...rounded((w, h) => Math.min(w, h) / 2),
    textBox: (w, h) => pad(w, h, 0.12, 0.12),
  },
  { name: `${lib}.topic`, library: lib, defaultSize: { w: 160, h: 60 }, child: `${lib}.subtopic`, ...rounded(14), textBox: (w, h) => pad(w, h, 0.08, 0.1) },
  {
    name: `${lib}.subtopic`,
    library: lib,
    defaultSize: { w: 140, h: 40 },
    open: true,
    outline(p, w, h) {
      p.moveTo(0, h)
      p.lineTo(w, h)
    },
    contains: inBox,
    textBox: (w, h) => ({ x: 4, y: 0, w: Math.max(1, w - 8), h: Math.max(1, h - 4) }),
    // Branches meet the line's ends.
    anchors: anchorsAt((w, h) => ({ top: [w / 2, 0], right: [w, h], bottom: [w / 2, h], left: [0, h] })),
  },
]

export function registerMindmapShapes(): void {
  MINDMAP_SHAPES.forEach(registerShape)
}
