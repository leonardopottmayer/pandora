import { useEffect, useState } from 'react'
import { theme } from 'antd'
import { fetchBlob } from '@/lib/api/blob'
import { pictureUrl } from '../services/whiteboards.service'

/**
 * A board's last picture (the web uploads one as it saves), as its thumbnail; an empty box when it has none. `at` changes when the board
 * does, so a newer picture is fetched.
 */
export function BoardThumb({ id, hasPicture, at, className }: { id: string; hasPicture: boolean; at: string | null; className?: string }) {
  const { token } = theme.useToken()
  const [url, setUrl] = useState<string | null>(null)

  useEffect(() => {
    if (!hasPicture) return
    let alive = true
    let made: string | null = null
    fetchBlob(pictureUrl(id))
      .then((blob) => {
        if (!alive) return
        made = URL.createObjectURL(blob)
        setUrl(made)
      })
      .catch(() => {})
    return () => {
      alive = false
      if (made) URL.revokeObjectURL(made)
    }
  }, [id, hasPicture, at])

  return (
    <div className={`shrink-0 overflow-hidden rounded ${className ?? ''}`} style={{ background: token.colorFillTertiary, border: `1px solid ${token.colorBorderSecondary}` }}>
      {hasPicture && url && <img src={url} alt="" className="h-full w-full object-contain" />}
    </div>
  )
}
