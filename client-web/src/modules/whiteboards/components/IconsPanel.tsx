import { useTranslation } from 'react-i18next'
import { Button, Input, Segmented, Spin, Tooltip, Typography, theme } from 'antd'
import { useEffect, useState } from 'react'
import { brandColor, groupIcons, iconPath, loadCloudSets, loadIconCatalog, loadIconSet, readableOn, searchEmoji, searchIcons, type IconCatalog, type IconEntry } from '../engine/icons'

/** An icon drawn as the board draws it: a general icon stroked, a logo filled in its brand color, a cloud icon as it is. */
export function IconGlyph({ icon, color, size = 22 }: { icon: string; color?: string; size?: number }) {
  const found = iconPath(icon)
  if (typeof found === 'string') return <span style={{ width: size, height: size, display: 'inline-block' }} />
  if ('url' in found) return <img src={found.url} width={size} height={size} alt="" aria-hidden />
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" aria-hidden>
      {found.logo ? (
        <path d={found.d} fill={color ?? 'currentColor'} />
      ) : (
        <path d={found.d} fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round" />
      )}
    </svg>
  )
}

type Kind = 'logos' | 'icons' | 'cloud' | 'emoji'

/** Where the panel was left, so it opens there again while the page lives. */
const last: { kind: Kind; group: Record<Kind, string> } = { kind: 'logos', group: { logos: 'cloud', icons: 'arrows', cloud: 'AWS · Compute', emoji: 'smileys_people' } }

/** The packs' logos and icons: a tab for each, their groups on the left; a search looks through all of them. */
export function IconsPanel({ onIcon }: { onIcon: (icon: string) => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [search, setSearch] = useState('')
  const [catalog, setCatalog] = useState<IconCatalog | null>(null)
  const [kind, setKind] = useState<Kind>(last.kind)
  const [group, setGroup] = useState(last.group[last.kind])
  // The cloud sets and the emoji are large: loaded when their tab first opens.
  const [cloudReady, setCloudReady] = useState(false)
  const [emojiReady, setEmojiReady] = useState(false)
  useEffect(() => {
    void loadIconCatalog().then(setCatalog)
  }, [])
  useEffect(() => {
    if (kind === 'cloud' && !cloudReady) void loadCloudSets().then(() => setCloudReady(true))
    if (kind === 'emoji' && !emojiReady) void loadIconSet('emoji').then(() => setEmojiReady(true))
  }, [kind, cloudReady, emojiReady])

  const pick = (k: Kind, g = last.group[k]) => {
    last.kind = k
    last.group[k] = g
    setKind(k)
    setGroup(g)
  }
  // Cloud groups carry the vendor's own names (`AWS · Compute`).
  const label = (k: Kind, g: string) => (k === 'cloud' ? g : t(`whiteboards.icons.${k === 'logos' ? 'groups' : k === 'emoji' ? 'emojiGroups' : 'categories'}.${g}`))
  const term = search.trim()
  const waiting = (kind === 'cloud' && !cloudReady) || (kind === 'emoji' && !emojiReady)
  // On the stickers tab a search looks through the emoji; elsewhere through the icons and logos.
  const shown: IconEntry[] = !catalog || waiting ? [] : term ? (kind === 'emoji' ? searchEmoji(term) : searchIcons(term)) : groupIcons(kind, group)

  return (
    <div className="flex w-[34rem] max-w-[90vw] flex-col gap-2">
      <Input.Search allowClear autoFocus size="small" placeholder={t('whiteboards.icons.search')} onChange={(e) => setSearch(e.target.value)} />
      {(!term || kind === 'emoji') && (
        <Segmented
          block
          size="small"
          value={kind}
          onChange={(k) => pick(k as Kind)}
          options={[
            { value: 'logos', label: t('whiteboards.icons.logos') },
            { value: 'icons', label: t('whiteboards.icons.icons') },
            { value: 'cloud', label: t('whiteboards.icons.cloud') },
            { value: 'emoji', label: t('whiteboards.icons.stickers') },
          ]}
        />
      )}
      {(!catalog || waiting) && <Spin size="small" />}
      {catalog && (
        <div className="flex h-80 gap-2">
          {!term && (
            <div className="flex w-48 shrink-0 flex-col gap-0.5 overflow-y-auto" role="listbox" aria-label={t('whiteboards.icons.groupsLabel')}>
              {Object.keys(catalog[kind])
                // The emoji keep Unicode's order of categories.
                .sort((a, b) => (kind === 'emoji' ? 0 : label(kind, a).localeCompare(label(kind, b))))
                .map((g) => (
                  <Button
                    key={g}
                    size="small"
                    type={g === group ? 'primary' : 'text'}
                    role="option"
                    aria-selected={g === group}
                    className="!h-auto !justify-start !whitespace-normal !py-1 text-left"
                    onClick={() => pick(kind, g)}
                  >
                    {label(kind, g)}
                  </Button>
                ))}
            </div>
          )}
          <div className="min-w-0 flex-1 overflow-y-auto">
            {!shown.length && <Typography.Text type="secondary" className="text-xs">{t('whiteboards.icons.none')}</Typography.Text>}
            <div className="grid grid-cols-[repeat(auto-fill,minmax(2.25rem,1fr))] gap-1">
              {shown.map(({ icon, title }) => (
                <Tooltip key={icon} title={title} mouseEnterDelay={0.4}>
                  <Button
                    type="text"
                    aria-label={title}
                    icon={<IconGlyph icon={icon} color={brandColor(icon) && readableOn(brandColor(icon)!, token.colorBgElevated, token.colorText)} />}
                    onClick={() => onIcon(icon)}
                  />
                </Tooltip>
              ))}
            </div>
          </div>
        </div>
      )}
    </div>
  )
}
