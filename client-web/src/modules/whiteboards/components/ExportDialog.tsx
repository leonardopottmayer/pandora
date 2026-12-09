import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Checkbox, Form, Modal, Radio } from 'antd'
import type { Engine } from '../engine/Engine'
import type { EngineHost } from '../engine/host'
import { renderPdf, renderPng, renderSvg, type ExportSource } from '../engine/export/export'

type What = 'board' | 'frame' | 'selection'
type Format = 'png' | 'svg' | 'pdf'

interface Props {
  open: boolean
  engine: Engine | null
  /** The board drawn in the light theme, whoever exports (spec Q6). */
  host: EngineHost | null
  boardName: string
  onClose: () => void
}

/** Exports the board, the selected frame or the selection to PNG, SVG or PDF (spec Q6). */
export function ExportDialog({ open, engine, host, boardName, onClose }: Props) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const frame = open ? engine?.selectedFrame() ?? null : null
  const hasSelection = open && !!engine && engine.exportSource('selection', host!) !== null
  const [what, setWhat] = useState<What>('board')
  const [format, setFormat] = useState<Format>('png')
  const [scale, setScale] = useState(2)
  const [transparent, setTransparent] = useState(false)
  const [busy, setBusy] = useState(false)
  const target: What = what === 'frame' && !frame ? 'board' : what === 'selection' && !hasSelection ? 'board' : what

  async function run() {
    if (!engine || !host) return
    const source = engine.exportSource(target, host)
    if (!source) {
      message.info(t('whiteboards.export.empty'))
      return
    }
    setBusy(true)
    const started = performance.now()
    try {
      const sources: ExportSource[] = format === 'pdf' && target === 'board' && engine.frames().length ? engine.frameSources(host) : [source]
      const blob =
        format === 'png' ? await renderPng(source, scale, transparent)
        : format === 'svg' ? new Blob([await renderSvg(source)], { type: 'image/svg+xml' })
        : await renderPdf(sources)
      console.info(`[whiteboards] ${target} to ${format} in ${Math.round(performance.now() - started)} ms (${source.items.length} items)`)
      const title = target === 'frame' && frame && typeof frame.title === 'string' && frame.title ? ` - ${frame.title}` : ''
      download(blob, `${boardName}${title}.${format}`.replace(/[\\/:*?"<>|]/g, '_'))
      onClose()
    } catch (err) {
      console.error(err)
      message.error(t('whiteboards.export.error'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal
      open={open}
      title={t('whiteboards.export.title')}
      okText={t('whiteboards.export.export')}
      cancelText={t('common.cancel')}
      confirmLoading={busy}
      onOk={() => void run()}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form layout="vertical">
        <Form.Item label={t('whiteboards.export.what')}>
          <Radio.Group value={target} onChange={(e) => setWhat(e.target.value as What)}>
            <Radio value="board">{t('whiteboards.export.board')}</Radio>
            <Radio value="frame" disabled={!frame}>{t('whiteboards.export.frame')}</Radio>
            <Radio value="selection" disabled={!hasSelection}>{t('whiteboards.export.selection')}</Radio>
          </Radio.Group>
        </Form.Item>
        <Form.Item label={t('whiteboards.export.format')} extra={format === 'pdf' && target === 'board' ? t('whiteboards.export.pdfFrames') : undefined}>
          <Radio.Group value={format} onChange={(e) => setFormat(e.target.value as Format)} optionType="button">
            <Radio value="png">PNG</Radio>
            <Radio value="svg">SVG</Radio>
            <Radio value="pdf">PDF</Radio>
          </Radio.Group>
        </Form.Item>
        {format === 'png' && (
          <>
            <Form.Item label={t('whiteboards.export.scale')}>
              <Radio.Group value={scale} onChange={(e) => setScale(e.target.value as number)} optionType="button">
                {[1, 2, 4].map((s) => <Radio key={s} value={s}>{s}x</Radio>)}
              </Radio.Group>
            </Form.Item>
            <Checkbox checked={transparent} onChange={(e) => setTransparent(e.target.checked)}>{t('whiteboards.export.transparent')}</Checkbox>
          </>
        )}
      </Form>
    </Modal>
  )
}

function download(blob: Blob, name: string) {
  const url = URL.createObjectURL(blob)
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = name
  document.body.appendChild(anchor)
  anchor.click()
  anchor.remove()
  setTimeout(() => URL.revokeObjectURL(url), 10_000)
}
