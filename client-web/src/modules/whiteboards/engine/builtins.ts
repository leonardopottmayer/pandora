import { registerConnector } from './items/connector/connector'
import { registerFrame } from './items/frame/frame'
import { registerGroup } from './items/group/group'
import { registerImage } from './items/image/image'
import { registerPen } from './items/pen/pen'
import { registerShapeType } from './items/shape/shape'
import { registerSticky } from './items/sticky/sticky'
import { registerUnknown } from './items/unknown/unknown'
import { registerBasicShapes } from './shapes/basic'

let registered = false

/** Registers the types and shapes that come with the engine, the same way a plugin would add its own. */
export function registerBuiltins(): void {
  if (registered) return
  registered = true
  registerUnknown()
  registerSticky()
  registerShapeType()
  registerConnector()
  registerFrame()
  registerGroup()
  registerImage()
  registerPen()
  registerBasicShapes()
}
