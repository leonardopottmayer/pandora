import { theme } from 'antd'
import { useEffect, useRef } from 'react'
import { drawShapeIcon } from '../engine/shapeIcon'

/** A shape drawn by the engine, in the text color around it. */
export function ShapeIcon({ shape, size = 18 }: { shape: string; size?: number }) {
  const canvas = useRef<HTMLCanvasElement>(null)
  const { token } = theme.useToken()
  useEffect(() => {
    const c = canvas.current
    if (c) drawShapeIcon(c, shape, size, getComputedStyle(c).color, token.fontFamily)
  })
  return <canvas ref={canvas} aria-hidden style={{ width: size, height: size }} />
}
