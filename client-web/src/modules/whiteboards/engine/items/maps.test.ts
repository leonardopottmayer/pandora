import { describe, expect, it } from 'vitest'
import type { BoardItem } from '../model'
import { TextLayoutCache } from '../textLayout'
import { journeyType, scoreOf, stagesOf, withLanes, withStages } from './journey'
import { activitiesOf, mapLayout, moveStory, storiesOf, storyMapType, withParts } from './storymap'

const fit = { layout: new TextLayoutCache(), measure: (text: string) => text.length * 10, family: 'sans' }
const item = (type: string, data: BoardItem['data']): BoardItem => ({ id: 'm', type, x: 0, y: 0, w: 1200, h: 600, rotation: 0, z: 1, data }) as BoardItem

describe('journey map', () => {
  const journey = () => item('journey', journeyType.create({}))

  it('drags an emotion point to a whole score from -2 to 2', () => {
    const map = journey()
    const stage = stagesOf(map)[0]
    const at = journeyType.divider!.at(map, { x: 140 + (1200 - 140) / 5 / 2, y: 0 }, 2000, fit)
    expect(at).not.toBeNull()
    const top = journeyType.divider!.move(map, at!, { x: 0, y: -10000 }, { x: 0, y: 0 }, fit)
    expect(scoreOf({ ...map, data: top }, stage.id)).toBe(2)
    const bottom = journeyType.divider!.move(map, at!, { x: 0, y: 10000 }, { x: 0, y: 0 }, fit)
    expect(scoreOf({ ...map, data: bottom }, stage.id)).toBe(-2)
  })

  it('a removed stage or lane takes its notes and scores with it', () => {
    const map = journey()
    const [first, ...rest] = stagesOf(map)
    const data = withStages(map, rest)
    expect(JSON.stringify(data.cells)).not.toContain(first.id)
    expect(Object.keys(data.scores as object)).not.toContain(first.id)
    const lanes = withLanes(map, [])
    expect(lanes.cells).toEqual({})
  })
})

describe('story map', () => {
  const map = () => item('storymap', storyMapType.create({}))

  it('moves a story to the cell it is dropped on', () => {
    const m = map()
    const layout = mapLayout(m, fit)
    const story = layout.cards[0]
    // The last column, the second release band.
    const band = layout.bands[1]
    const data = moveStory(m, story.index, { x: 1199, y: band.y + 5 }, fit)
    const moved = storiesOf({ ...m, data }).find((s) => s.id === story.story.id)!
    expect(moved.release).toBe(band.release.id)
    expect(moved.step).toBe(layout.columns.at(-1)!.step!.id)
  })

  it('the + in a cell adds a story there', () => {
    const m = map()
    const layout = mapLayout(m, fit)
    const band = layout.bands[0]
    const data = storyMapType.click!(m, { x: layout.x(0) + layout.w / 2, y: band.y + band.h - 15 }, fit)
    expect(storiesOf({ ...m, data: data! }).length).toBe(storiesOf(m).length + 1)
  })

  it('removing an activity drops its steps and their stories', () => {
    const m = map()
    const data = withParts(m, { activities: activitiesOf(m).slice(1) })
    expect(storiesOf({ ...m, data }).length).toBeLessThan(storiesOf(m).length)
    expect((data.steps as unknown[]).length).toBe(4)
  })
})
