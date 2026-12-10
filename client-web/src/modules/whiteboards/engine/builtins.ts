import { registerCard } from './items/card/card'
import { registerCode } from './items/code/code'
import { registerConnector } from './items/connector/connector'
import { registerFrame } from './items/frame/frame'
import { registerGrid } from './items/grid/grid'
import { registerGroup } from './items/group/group'
import { registerIcon } from './items/icon/icon'
import { registerImage } from './items/image/image'
import { registerPen } from './items/pen/pen'
import { registerShapeType } from './items/shape/shape'
import { registerSticky } from './items/sticky/sticky'
import { registerText } from './items/text/text'
import { registerUnknown } from './items/unknown/unknown'
import { registerAiShapes } from './shapes/ai'
import { registerBasicShapes } from './shapes/basic'
import { registerBpmnShapes } from './shapes/bpmn'
import { registerDfdShapes } from './shapes/dfd'
import { registerErShapes } from './shapes/er'
import { registerFlowchartShapes } from './shapes/flowchart'
import { registerMindmapShapes } from './shapes/mindmap'
import { registerOrgShapes } from './shapes/org'
import { registerUmlShapes } from './shapes/uml'
import { registerVsmShapes } from './shapes/vsm'
import { registerSwimlane } from './items/swimlane/swimlane'

let registered = false

/** Registers the types and shapes that come with the engine, the same way a plugin would add its own. */
export function registerBuiltins(): void {
  if (registered) return
  registered = true
  registerUnknown()
  registerSticky()
  registerText()
  registerShapeType()
  registerConnector()
  registerFrame()
  registerGroup()
  registerImage()
  registerIcon()
  registerPen()
  registerSwimlane()
  registerCode()
  registerGrid()
  registerCard()
  registerBasicShapes()
  registerFlowchartShapes()
  registerOrgShapes()
  registerMindmapShapes()
  registerBpmnShapes()
  registerUmlShapes()
  registerErShapes()
  registerDfdShapes()
  registerVsmShapes()
  registerAiShapes()
}
