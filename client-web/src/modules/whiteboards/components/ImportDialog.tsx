import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, App, Button, Input, Modal, Radio, Upload } from 'antd'
import { UploadOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import type { Engine } from '../engine/Engine'
import { importDiagram, type DiagramFormat } from '../services/whiteboards.service'

interface Props {
  open: boolean
  engine: Engine | null
  onClose: () => void
}

const MAX_BYTES = 500 * 1024

/** Mermaid code pasted or a .drawio file picked, drawn in the middle of the view as one undo step. */
export function ImportDialog({ open, engine, onClose }: Props) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [format, setFormat] = useState<DiagramFormat>('mermaid')
  const [source, setSource] = useState('')
  const [file, setFile] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function run() {
    if (!engine || !source.trim()) return
    setBusy(true)
    setError(null)
    try {
      const { items, warnings } = await importDiagram(format, source)
      engine.insert(items)
      if (warnings.length) message.warning({ content: [t('whiteboards.import.warnings', { count: warnings.length }), ...warnings.slice(0, 5)].join('\n'), style: { whiteSpace: 'pre-line' } })
      close()
    } catch (err) {
      setError(toErrorMessage(err, t('whiteboards.import.error')))
    } finally {
      setBusy(false)
    }
  }

  function close() {
    setSource('')
    setFile(null)
    setError(null)
    onClose()
  }

  async function pick(picked: File) {
    if (picked.size > MAX_BYTES) setError(t('whiteboards.import.tooBig'))
    else {
      setSource(await picked.text())
      setFile(picked.name)
      setError(null)
    }
    return false
  }

  return (
    <Modal
      open={open}
      title={t('whiteboards.import.title')}
      onCancel={close}
      onOk={() => void run()}
      okText={t('whiteboards.import.import')}
      okButtonProps={{ disabled: !source.trim(), loading: busy }}
      width={640}
      destroyOnHidden
    >
      <div className="flex flex-col gap-3">
        <Radio.Group
          value={format}
          onChange={(e) => {
            setFormat(e.target.value as DiagramFormat)
            setSource('')
            setFile(null)
            setError(null)
          }}
          optionType="button"
          options={[
            { value: 'mermaid', label: 'Mermaid' },
            { value: 'drawio', label: 'draw.io' },
          ]}
        />
        {format === 'mermaid' ? (
          <>
            <Input.TextArea
              value={source}
              onChange={(e) => setSource(e.target.value)}
              rows={12}
              placeholder={'flowchart LR\n  A[Start] --> B{OK?}\n  B -->|yes| C[Done]'}
              style={{ fontFamily: 'monospace' }}
              autoFocus
            />
            <span className="text-xs opacity-70">{t('whiteboards.import.mermaidHint')}</span>
          </>
        ) : (
          <>
            <Upload accept=".drawio,.xml" showUploadList={false} beforeUpload={(f) => pick(f)}>
              <Button icon={<UploadOutlined />}>{file ?? t('whiteboards.import.pickFile')}</Button>
            </Upload>
            <span className="text-xs opacity-70">{t('whiteboards.import.drawioHint')}</span>
          </>
        )}
        {error && <Alert type="error" showIcon message={error} />}
      </div>
    </Modal>
  )
}
