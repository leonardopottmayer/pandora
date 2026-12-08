import { useEffect, useRef } from 'react'
import { Area, Bar, Column, Line, Pie, Scatter, Treemap } from '@ant-design/plots'
import { usePreferences } from '@/modules/identity/context/preferences-context'

const PLOTS = { area: Area, bar: Bar, column: Column, line: Line, pie: Pie, scatter: Scatter, treemap: Treemap }

export type PlotType = keyof typeof PLOTS

/** The datum under the pointer when a mark is clicked (the row the chart was given). */
export type PlotClick = (datum: Record<string, unknown>) => void

/**
 * The one place that imports the chart library, so the screens that draw charts load it on demand (`lazy`) and
 * screens without charts never download it. The background stays transparent: the card's panel draws the surface.
 */
export default function Plot({ type, config, onClick }: { type: PlotType; config: Record<string, unknown>; onClick?: PlotClick }) {
  const { isDark } = usePreferences()
  // The library subscribes to events once, when the chart is created; the ref hands it the latest handler,
  // so a click after the data changed (opening a category) acts on what is on screen.
  const click = useRef(onClick)
  useEffect(() => {
    click.current = onClick
  }, [onClick])

  const Component = PLOTS[type] as React.ComponentType<Record<string, unknown>>
  return (
    <Component
      autoFit
      theme={isDark ? 'classicDark' : 'classic'}
      {...config}
      onEvent={(_: unknown, event: { type?: string; data?: { data?: Record<string, unknown> } }) => {
        const datum = event.type === 'click' ? event.data?.data : undefined
        if (datum) click.current?.(datum)
      }}
    />
  )
}
