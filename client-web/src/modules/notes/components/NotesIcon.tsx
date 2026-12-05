import { createElement, type CSSProperties, type ReactNode } from 'react'
import { useAntIcons, useFaIcons } from '../hooks/useIconPack'
import { useMediaPathUrls } from '../hooks/useMediaUrls'
import { mediaPath } from '../lib/media'
import { ICON_COLORS, parseIcon, type FaPack, type IconColor } from '../lib/pageIcon'

interface NotesIconProps {
  icon: string | null | undefined
  /** Shown when there is no icon. */
  fallback?: ReactNode
  /** In px; by default the icon is as big as the surrounding text (1em). */
  size?: number
  className?: string
}

/**
 * A page's, space's or folder's icon, whatever its kind: an emoji, an Ant or Font Awesome icon in its
 * color, or a library image. Every place that shows an icon draws it through here.
 */
export function NotesIcon({ icon, fallback = null, size, className }: NotesIconProps) {
  const parsed = parseIcon(icon)
  if (!parsed) return <>{fallback}</>

  const box: CSSProperties = { display: 'inline-flex', alignItems: 'center', justifyContent: 'center', lineHeight: 1, fontSize: size, flexShrink: 0 }
  if (parsed.kind === 'emoji') return <span className={className} style={box}>{parsed.emoji}</span>
  if (parsed.kind === 'ant') return <AntIcon name={parsed.name} color={parsed.color} style={box} className={className} />
  if (parsed.kind === 'fa') return <FaIcon pack={parsed.pack} name={parsed.name} color={parsed.color} style={box} className={className} />
  return <MediaIcon id={parsed.id} style={box} className={className} />
}

function tint(color: IconColor | null): string | undefined {
  return color ? ICON_COLORS[color] : undefined
}

function AntIcon({ name, color, style, className }: { name: string; color: IconColor | null; style: CSSProperties; className?: string }) {
  // The icon comes from a lazily loaded map, not from a component made here: it is the same one every render.
  const icon = useAntIcons()?.get(name)
  return (
    <span className={className} style={{ ...style, color: tint(color), width: '1em', height: '1em' }}>
      {icon && createElement(icon)}
    </span>
  )
}

function FaIcon({ pack, name, color, style, className }: { pack: FaPack; name: string; color: IconColor | null; style: CSSProperties; className?: string }) {
  const glyph = useFaIcons(pack)?.get(name)
  return (
    <span className={className} style={{ ...style, color: tint(color), width: '1em', height: '1em' }}>
      {glyph && (
        <svg viewBox={`0 0 ${glyph.width} ${glyph.height}`} width="1em" height="1em" fill="currentColor" aria-hidden="true">
          {(Array.isArray(glyph.path) ? glyph.path : [glyph.path]).map((d, index) => <path key={index} d={d} />)}
        </svg>
      )}
    </span>
  )
}

function MediaIcon({ id, style, className }: { id: string; style: CSSProperties; className?: string }) {
  // The original: a small image has no thumbnail, and the icon text does not say which kind it is.
  const path = mediaPath(id)
  const src = useMediaPathUrls([path]).get(path)
  return (
    <span className={className} style={{ ...style, width: '1em', height: '1em' }}>
      {src && <img src={src} alt="" style={{ width: '100%', height: '100%', objectFit: 'cover', borderRadius: '0.15em' }} />}
    </span>
  )
}
