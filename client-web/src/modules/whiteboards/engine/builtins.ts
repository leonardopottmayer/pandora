import { registerCard } from './items/card'
import { registerCode } from './items/code'
import { registerDbTable } from './items/dbtable'
import { registerSequence } from './items/sequence'
import { registerChart } from './items/chart'
import { registerGrid } from './items/grid'
import { registerSwimlane } from './items/swimlane'
import { registerConnector } from './items/connector/connector'
import { registerFrame } from './items/frame'
import { registerGroup } from './items/group'
import { registerIcon } from './items/icon'
import { registerImage } from './items/image'
import { registerRecords } from './items/records'
import { registerDoc } from './items/doc'
import { registerSlide } from './items/slide'
import { registerJourney } from './items/journey'
import { registerStoryMap } from './items/storymap'
import { registerPen } from './items/pen'
import { registerShapeType } from './items/shape'
import { registerSticky } from './items/sticky'
import { registerText } from './items/text'
import { registerUnknown } from './items/unknown'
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
import { registerWireframeShapes } from './shapes/wireframe'

let registered = false

/** Registers the types and the shapes' geometry that come with the engine, the same way a plugin would add its own. */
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
  registerIcon()
  registerImage()
  registerPen()
  registerCode()
  registerCard()
  registerGrid()
  registerSwimlane()
  registerDbTable()
  registerSequence()
  registerChart()
  registerRecords()
  registerDoc()
  registerSlide()
  registerJourney()
  registerStoryMap()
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
  registerWireframeShapes()
}
