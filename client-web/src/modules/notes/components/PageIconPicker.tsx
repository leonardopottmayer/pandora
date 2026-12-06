import { lazy, Suspense, useDeferredValue, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Empty, Flex, Input, Popover, Segmented, Spin, Tabs, Tooltip, Typography } from 'antd'
import { FileTextOutlined, PictureOutlined, SearchOutlined } from '@ant-design/icons'
import { NotesIcon } from './NotesIcon'
import { MediaPickerModal } from './library/MediaPickerModal'
import { useAntIcons, useFaIcons } from '../hooks/useIconPack'
import { encodeIcon, ICON_COLORS, parseIcon, recolorIcon, type FaPack, type IconColor } from '../lib/pageIcon'

const IconPickerEmoji = lazy(() => import('./IconPickerEmoji'))

interface PageIconPickerProps {
  value: string | null
  onChange: (icon: string | null) => void
  /** `large` is the page header's: the icon as big as the title. */
  size?: 'default' | 'large'
}

type Library = 'all' | 'ant' | 'fa'
type Choice = { key: string; label: string; icon: string }

// The grid draws a batch and the next one as it is scrolled: all 3,000 at once make the picker slow to open.
const BATCH = 270
const FA_PACKS: FaPack[] = ['fas', 'far', 'fab']

/**
 * Sets the icon of a page, space or folder: any emoji, an Ant or Font Awesome icon in one of a few
 * colors, or an image from the Notes library. The libraries load only when the picker opens.
 */
export function PageIconPicker({ value, onChange, size = 'default' }: PageIconPickerProps) {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  const [tab, setTab] = useState(() => (parseIcon(value)?.kind === 'ant' || parseIcon(value)?.kind === 'fa' ? 'icons' : parseIcon(value)?.kind === 'media' ? 'image' : 'emoji'))
  const [pickingImage, setPickingImage] = useState(false)

  function choose(icon: string | null) {
    onChange(icon)
    setOpen(false)
  }

  const content = (
    <div style={{ width: 360 }}>
      <Tabs
        size="small"
        activeKey={tab}
        onChange={setTab}
        tabBarExtraContent={
          <Button size="small" type="text" disabled={value === null} onClick={() => choose(null)}>
            {t('notes.iconRemove')}
          </Button>
        }
        items={[
          {
            key: 'emoji',
            label: t('notes.iconPicker.tabs.emoji'),
            children: (
              <Suspense fallback={<Spin className="block py-8 text-center" />}>
                {open && tab === 'emoji' && <IconPickerEmoji onPick={choose} />}
              </Suspense>
            ),
          },
          {
            key: 'icons',
            label: t('notes.iconPicker.tabs.icons'),
            children: open && tab === 'icons' && <IconGrid value={value} onPick={choose} onRecolor={onChange} />,
          },
          {
            key: 'image',
            label: t('notes.iconPicker.tabs.image'),
            children: (
              <Flex vertical gap={8} align="center" className="py-4">
                {parseIcon(value)?.kind === 'media' && <NotesIcon icon={value} size={56} />}
                <Button icon={<PictureOutlined />} onClick={() => {
                    // The popover sits above modals: close it first, or the library opens behind it.
                    setOpen(false)
                    setPickingImage(true)
                  }}>
                  {t('notes.iconPicker.chooseImage')}
                </Button>
                <Typography.Text type="secondary" className="text-center text-xs">
                  {t('notes.iconPicker.imageHint')}
                </Typography.Text>
              </Flex>
            ),
          },
        ]}
      />
    </div>
  )

  return (
    <>
      <Popover open={open} onOpenChange={setOpen} trigger="click" placement="bottomLeft" content={content} destroyOnHidden>
        <Tooltip title={t('notes.icon')}>
          <Button
            type="text"
            aria-label={t('notes.icon')}
            style={
              size === 'large'
                ? { fontSize: 40, height: 56, flexShrink: 0, padding: '0 6px' }
                : { fontSize: 20, flexShrink: 0, padding: '0 6px' }
            }
          >
            <NotesIcon icon={value} fallback={<FileTextOutlined style={{ opacity: 0.45 }} />} />
          </Button>
        </Tooltip>
      </Popover>
      <MediaPickerModal
        open={pickingImage}
        kind="image"
        onPick={(item) => {
          setPickingImage(false)
          choose(encodeIcon({ kind: 'media', id: item.id }))
        }}
        onClose={() => setPickingImage(false)}
      />
    </>
  )
}

/** Ant and Font Awesome icons, searched by name, in the chosen color. */
function IconGrid({ value, onPick, onRecolor }: { value: string | null; onPick: (icon: string) => void; onRecolor: (icon: string | null) => void }) {
  const { t } = useTranslation()
  const [library, setLibrary] = useState<Library>('all')
  const [query, setQuery] = useState('')
  const search = useDeferredValue(query.trim().toLowerCase())
  const current = parseIcon(value)
  const [color, setColor] = useState<IconColor | null>(current?.kind === 'ant' || current?.kind === 'fa' ? current.color : null)
  // How many are drawn, for the current search; a new search starts from one batch again.
  const filter = `${library}|${search}`
  const [drawn, setDrawn] = useState({ filter, count: BATCH })
  const count = drawn.filter === filter ? drawn.count : BATCH

  const ant = useAntIcons(library !== 'fa')
  const solid = useFaIcons('fas', library !== 'ant')
  const regular = useFaIcons('far', library !== 'ant')
  const brands = useFaIcons('fab', library !== 'ant')
  const loading = (library !== 'fa' && !ant) || (library !== 'ant' && (!solid || !regular || !brands))

  const choices = useMemo(() => {
    const all: Choice[] = []
    if (library !== 'fa' && ant) {
      for (const name of ant.keys()) {
        // Searched without the style suffix, the way the names read: "home", not "homeoutlined".
        const label = name.replace(/(Outlined|Filled|TwoTone)$/, (style) => ` ${style.toLowerCase()}`)
        all.push({ key: `ant:${name}`, label, icon: `ant:${name}` })
      }
    }
    if (library !== 'ant') {
      const packs = { fas: solid, far: regular, fab: brands }
      for (const pack of FA_PACKS) {
        for (const name of packs[pack]?.keys() ?? []) all.push({ key: `${pack}:${name}`, label: `${name} ${pack}`, icon: `${pack}:${name}` })
      }
    }
    return search ? all.filter((choice) => choice.label.toLowerCase().includes(search)) : all
  }, [library, ant, solid, regular, brands, search])

  function pick(icon: string) {
    const parsed = parseIcon(icon)
    const stored = parsed && (parsed.kind === 'ant' || parsed.kind === 'fa') ? encodeIcon({ ...parsed, color }) : null
    if (stored) onPick(stored)
  }

  function recolor(next: IconColor | null) {
    setColor(next)
    // The icon already chosen follows the color right away, as in Notion.
    if (current?.kind === 'ant' || current?.kind === 'fa') onRecolor(recolorIcon(value, next))
  }

  return (
    <Flex vertical gap={8}>
      <Input
        autoFocus
        allowClear
        size="small"
        prefix={<SearchOutlined />}
        placeholder={t('notes.iconPicker.search')}
        value={query}
        onChange={(event) => setQuery(event.target.value)}
      />
      <Flex justify="space-between" align="center" gap={8} wrap>
        <Segmented
          size="small"
          value={library}
          onChange={(next) => setLibrary(next as Library)}
          options={(['all', 'ant', 'fa'] as const).map((key) => ({ value: key, label: t(`notes.iconPicker.libraries.${key}`) }))}
        />
        <Flex gap={4} role="radiogroup" aria-label={t('notes.iconPicker.color')}>
          {([null, ...Object.keys(ICON_COLORS)] as (IconColor | null)[]).map((key) => (
            <Tooltip key={key ?? 'none'} title={t(`notes.iconPicker.colors.${key ?? 'none'}`)}>
              <button
                type="button"
                role="radio"
                aria-checked={color === key}
                aria-label={t(`notes.iconPicker.colors.${key ?? 'none'}`)}
                onClick={() => recolor(key)}
                className="h-4 w-4 cursor-pointer rounded-full p-0"
                style={{
                  background: key ? ICON_COLORS[key] : 'currentColor',
                  border: 'none',
                  outline: color === key ? '2px solid var(--ant-color-primary)' : 'none',
                  outlineOffset: 1,
                  opacity: key ? 1 : 0.6,
                }}
              />
            </Tooltip>
          ))}
        </Flex>
      </Flex>
      {loading ? (
        <Spin description={t('notes.iconPicker.loading')} className="block py-8 text-center" />
      ) : choices.length === 0 ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('notes.iconPicker.none')} />
      ) : (
        <>
          <div
            key={filter}
            className="grid max-h-72 grid-cols-9 gap-0.5 overflow-y-auto"
            style={{ color: color ? ICON_COLORS[color] : undefined }}
            onScroll={(event) => {
              const grid = event.currentTarget
              if (count < choices.length && grid.scrollTop + grid.clientHeight >= grid.scrollHeight - 120) setDrawn({ filter, count: count + BATCH })
            }}
          >
            {choices.slice(0, count).map((choice) => (
              <Tooltip key={choice.key} title={choice.label} mouseEnterDelay={0.4}>
                <Button type="text" size="small" aria-label={choice.label} onClick={() => pick(choice.icon)} style={{ fontSize: 18, color: 'inherit' }}>
                  <NotesIcon icon={choice.icon} />
                </Button>
              </Tooltip>
            ))}
          </div>
          <Typography.Text type="secondary" className="text-xs">
            {t('notes.iconPicker.count', { count: choices.length })}
          </Typography.Text>
        </>
      )}
    </Flex>
  )
}
