import { registerSticky } from './items/sticky'
import { registerText } from './items/text'
import { registerUnknown } from './items/unknown'

let registered = false

/** Registers the types that come with the engine, the same way a plugin would add its own. */
export function registerBuiltins(): void {
  if (registered) return
  registered = true
  registerUnknown()
  registerSticky()
  registerText()
}
