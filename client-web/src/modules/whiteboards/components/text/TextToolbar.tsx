import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Editor } from '@tiptap/react'
import { Button, Divider, Input, Popover, Tooltip, theme } from 'antd'
import {
  AlignCenterOutlined,
  AlignLeftOutlined,
  AlignRightOutlined,
  BoldOutlined,
  CodeOutlined,
  FontColorsOutlined,
  HighlightOutlined,
  ItalicOutlined,
  LinkOutlined,
  OrderedListOutlined,
  StrikethroughOutlined,
  UnderlineOutlined,
  UnorderedListOutlined,
} from '@ant-design/icons'
import type { Rect } from '../../engine/geometry'
import type { Align } from '../../engine/textLayout'
import { PALETTE_NAMES } from '../../lib/palette'
import { linkOf } from './extensions'

interface Props {
  editor: Editor
  anchor: Rect
  align: Align
  linkOpen: boolean
  onLinkOpen: (open: boolean) => void
  resolve: (color: string) => string
  /** Left out where the text has no alignment of its own (a connector's label). */
  onAlign?: (align: Align) => void
}

/** The formatting bar over the item being edited. Its buttons keep the editor's focus and selection. */
export function TextToolbar({ editor, anchor, align, linkOpen, onLinkOpen, resolve, onAlign }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [href, setHref] = useState('')
  const chain = () => editor.chain().focus()

  const button = (key: string, icon: React.ReactNode, active: boolean, run: () => void, label = t(`whiteboards.text.${key}`)) => (
    <Tooltip key={key} title={label}>
      <Button
        type={active ? 'primary' : 'text'}
        size="small"
        icon={icon}
        aria-label={label}
        aria-pressed={active}
        onMouseDown={(e) => e.preventDefault()}
        onClick={run}
      />
    </Tooltip>
  )

  const colors = (mark: 'color' | 'highlight') => (
    <div className="grid grid-cols-6 gap-1">
      {PALETTE_NAMES.map((name) => (
        <button
          key={name}
          type="button"
          aria-label={t(`whiteboards.colors.${name}`)}
          title={t(`whiteboards.colors.${name}`)}
          onMouseDown={(e) => e.preventDefault()}
          onClick={() => chain().setMark(mark, { color: name }).run()}
          className="h-6 w-6 cursor-pointer rounded-full"
          style={{
            background: resolve(name),
            border: `2px solid ${editor.getAttributes(mark).color === name ? token.colorPrimary : token.colorBorderSecondary}`,
          }}
        />
      ))}
      <Button size="small" className="col-span-6" onMouseDown={(e) => e.preventDefault()} onClick={() => chain().unsetMark(mark).run()}>
        {t('whiteboards.text.noColor')}
      </Button>
    </div>
  )

  const swatch = (mark: 'color' | 'highlight', icon: React.ReactNode) => (
    <Popover key={mark} rootClassName="wb-text-ui" trigger="click" placement="bottom" content={colors(mark)}>
      {button(mark, icon, editor.isActive(mark), () => {})}
    </Popover>
  )

  function applyLink() {
    const value = linkOf(href)
    if (value) chain().extendMarkRange('link').setLink({ href: value }).run()
    onLinkOpen(false)
  }

  const linkForm = (
    <div className="flex w-72 gap-2">
      <Input
        autoFocus
        size="small"
        value={href}
        placeholder={t('whiteboards.text.linkPlaceholder')}
        onChange={(e) => setHref(e.target.value)}
        onPressEnter={applyLink}
        status={href && !linkOf(href) ? 'error' : undefined}
      />
      <Button size="small" type="primary" onClick={applyLink}>
        {t('common.save')}
      </Button>
      {editor.isActive('link') && (
        <Button size="small" danger onClick={() => (chain().extendMarkRange('link').unsetLink().run(), onLinkOpen(false))}>
          {t('whiteboards.text.removeLink')}
        </Button>
      )}
    </div>
  )

  const top = anchor.y - 52 >= 8 ? anchor.y - 52 : anchor.y + anchor.h + 12
  return (
    <div
      className="wb-text-ui absolute z-30 flex items-center gap-0.5 rounded-lg px-1 py-1"
      style={{
        left: Math.max(8, anchor.x + anchor.w / 2),
        top,
        transform: 'translateX(-50%)',
        background: token.colorBgElevated,
        boxShadow: token.boxShadowSecondary,
      }}
    >
      {button('bold', <BoldOutlined />, editor.isActive('bold'), () => chain().toggleBold().run())}
      {button('italic', <ItalicOutlined />, editor.isActive('italic'), () => chain().toggleItalic().run())}
      {button('underline', <UnderlineOutlined />, editor.isActive('underline'), () => chain().toggleUnderline().run())}
      {button('strike', <StrikethroughOutlined />, editor.isActive('strike'), () => chain().toggleStrike().run())}
      {button('code', <CodeOutlined />, editor.isActive('code'), () => chain().toggleCode().run())}
      <Popover
        rootClassName="wb-text-ui"
        open={linkOpen}
        onOpenChange={(open) => {
          if (open) setHref(editor.getAttributes('link').href ?? '')
          onLinkOpen(open)
        }}
        trigger="click"
        placement="bottom"
        content={linkForm}
      >
        {button('link', <LinkOutlined />, editor.isActive('link'), () => {})}
      </Popover>
      {swatch('color', <FontColorsOutlined />)}
      {swatch('highlight', <HighlightOutlined />)}
      <Divider orientation="vertical" className="!mx-1" />
      {button('bulleted', <UnorderedListOutlined />, editor.isActive('bulletList'), () => chain().toggleBulletList().run())}
      {button('numbered', <OrderedListOutlined />, editor.isActive('orderedList'), () => chain().toggleOrderedList().run())}
      {onAlign && (
        <>
          <Divider orientation="vertical" className="!mx-1" />
          {button('alignLeft', <AlignLeftOutlined />, align === 'left', () => onAlign('left'))}
          {button('alignCenter', <AlignCenterOutlined />, align === 'center', () => onAlign('center'))}
          {button('alignRight', <AlignRightOutlined />, align === 'right', () => onAlign('right'))}
        </>
      )}
    </div>
  )
}
