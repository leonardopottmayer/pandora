/** Small outlines of the basic shapes for the toolbar. */
const PATHS: Record<string, string> = {
  'basic.rectangle': 'M3 5h14v10H3z',
  'basic.rounded': 'M6 5h8a3 3 0 0 1 3 3v4a3 3 0 0 1-3 3H6a3 3 0 0 1-3-3V8a3 3 0 0 1 3-3z',
  'basic.ellipse': 'M10 5c3.9 0 7 2.2 7 5s-3.1 5-7 5-7-2.2-7-5 3.1-5 7-5z',
  'basic.diamond': 'M10 3l7 7-7 7-7-7z',
  'basic.triangle': 'M10 4l7 12H3z',
}

export function ShapeIcon({ shape }: { shape: string }) {
  return (
    <svg width="18" height="18" viewBox="0 0 20 20" aria-hidden>
      <path d={PATHS[shape] ?? PATHS['basic.rectangle']} fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinejoin="round" />
    </svg>
  )
}
