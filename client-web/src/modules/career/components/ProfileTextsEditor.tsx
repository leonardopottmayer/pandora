import { useTranslation } from 'react-i18next'
import { App, Button, Input, Typography } from 'antd'
import { CopyOutlined } from '@ant-design/icons'
import { Marked } from 'marked'
import DOMPurify from 'dompurify'
import type { DocumentContent, DocumentItem, DocumentSection } from '../models'
import { bulletsFrom, descriptionText, TEXT_LIMITS } from '../lib/profiles'

const markdown = new Marked({ gfm: true })

/** One text as it is pasted on the platform: its limit, a warning above it when over, and a copy button. */
function Field({ label, value, limit, rows, onChange }: { label: string; value: string; limit?: number; rows: number; onChange: (v: string) => void }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const over = limit !== undefined && value.length > limit
  return (
    <div className="flex flex-col gap-1">
      <div className="flex items-center justify-between gap-2">
        <Typography.Text strong>{label}</Typography.Text>
        <div className="flex items-center gap-2">
          {limit !== undefined && <Typography.Text type={over ? 'danger' : 'secondary'} className="text-sm">{value.length}/{limit}</Typography.Text>}
          <Button size="small" icon={<CopyOutlined />} aria-label={t('career.documents.copy', { name: label })}
            onClick={() => navigator.clipboard.writeText(value).then(() => message.success(t('career.documents.copied')))} />
        </div>
      </div>
      {over && <Typography.Text type="danger" className="text-sm">{t('career.documents.overLimit', { limit })}</Typography.Text>}
      <Input.TextArea value={value} aria-label={label} autoSize={{ minRows: rows, maxRows: 24 }} onChange={(e) => onChange(e.target.value)} />
    </div>
  )
}

/** The LinkedIn and GitHub editor (spec §9.4): no template, one text per field to copy, the README rendered beside it. */
export function ProfileTextsEditor({ content, edit }: { content: DocumentContent; edit: (change: (draft: DocumentContent) => void) => void }) {
  const { t } = useTranslation()
  const at = (i: number) => (d: DocumentContent) => d.sections[i]
  const item = (i: number, j: number) => (d: DocumentContent) => d.sections[i].items![j]
  const name = (it: DocumentItem) => [it.title, it.company].filter(Boolean).join(' · ')

  const section = (s: DocumentSection, i: number) => {
    switch (s.kind) {
      case 'headline':
      case 'about':
        return <Field key={i} label={t(`career.documents.sections.${s.kind}`)} value={s.body ?? ''} limit={TEXT_LIMITS[s.kind]}
          rows={s.kind === 'about' ? 6 : 1} onChange={(v) => edit((d) => { at(i)(d).body = v })} />
      case 'readme':
        return (
          <div key={i} className="grid grid-cols-1 gap-4 lg:grid-cols-2">
            <Field label={t('career.documents.sections.readme')} value={s.body ?? ''} rows={14}
              onChange={(v) => edit((d) => { at(i)(d).body = v })} />
            <div className="markdown-body rounded-md border p-4" style={{ borderColor: 'var(--ant-color-border)' }}
              // Sanitized: the README is the user's (or the AI's) Markdown.
              dangerouslySetInnerHTML={{ __html: DOMPurify.sanitize(markdown.parse(s.body ?? '', { async: false })) }} />
          </div>
        )
      default:
        return (
          <div key={i} className="flex flex-col gap-4">
            <Typography.Title level={5} className="m-0">{t(`career.documents.sections.${s.kind}`)}</Typography.Title>
            {(s.items ?? []).map((it, j) => s.kind === 'repositories'
              ? <Field key={j} label={it.title ?? ''} value={it.description ?? ''} limit={TEXT_LIMITS.repository} rows={2}
                  onChange={(v) => edit((d) => { item(i, j)(d).description = v })} />
              : <Field key={j} label={name(it)} value={descriptionText(it)} limit={TEXT_LIMITS.experience} rows={4}
                  onChange={(v) => edit((d) => { item(i, j)(d).bullets = bulletsFrom(v, item(i, j)(d)) })} />)}
          </div>
        )
    }
  }

  return <div className="flex flex-col gap-6">{content.sections.map(section)}</div>
}
