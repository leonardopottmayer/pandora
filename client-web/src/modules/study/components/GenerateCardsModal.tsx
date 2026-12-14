import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Checkbox, InputNumber, Modal, Progress, Tag, Typography } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { useGenerateCards } from '../hooks/useStudy'
import { CARD_KINDS, type CardKind, type SourcePageDto } from '../models'

/**
 * Picks pages, kinds and an approximate count, then asks the Assistant page by page. Mounted only while
 * open, so each opening starts from the defaults. Stops at the first failure; drafts already made stay.
 */
export function GenerateCardsModal({ topicId, pages, initialPageIds, onClose, onDone }: {
  topicId: string
  pages: SourcePageDto[]
  /** Pages ticked at the start; by default the changed ones and those never generated from. */
  initialPageIds?: string[]
  onClose: () => void
  /** Called after a run that created drafts. */
  onDone: (drafts: number) => void
}) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const generate = useGenerateCards()
  const [pageIds, setPageIds] = useState<string[]>(
    () => initialPageIds ?? pages.filter((p) => p.changed || p.versionSeen === null).map((p) => p.pageId))
  const [kinds, setKinds] = useState<CardKind[]>(['basic', 'multiple-choice', 'short-answer'])
  const [perPage, setPerPage] = useState(5)
  const [progress, setProgress] = useState<{ done: number; title: string } | null>(null)

  const chosen = pages.filter((p) => pageIds.includes(p.pageId))

  const run = async () => {
    let drafts = 0, invalid = 0, repeated = 0
    for (const [i, page] of chosen.entries()) {
      setProgress({ done: i, title: page.title || t('study.sources.untitled') })
      try {
        const result = await generate.mutateAsync({ topicId, body: { pageId: page.pageId, kinds, perPage } })
        drafts += result.drafts.length
        invalid += result.invalid
        repeated += result.repeated
      } catch (err) {
        message.error(t('study.generate.pageFailed', { page: page.title || t('study.sources.untitled'), error: toErrorMessage(err, t('study.saveError')) }))
        break
      }
    }
    setProgress(null)
    if (drafts > 0 || invalid > 0 || repeated > 0)
      message.success(t('study.generate.done', { count: drafts, invalid, repeated }))
    if (drafts > 0) onDone(drafts)
    else onClose()
  }

  const running = progress !== null
  return (
    <Modal
      open
      title={t('study.generate.title')}
      okText={t('study.generate.run', { count: chosen.length })}
      cancelText={t('common.cancel')}
      onOk={run}
      onCancel={onClose}
      okButtonProps={{ disabled: !chosen.length || !kinds.length, loading: running }}
      cancelButtonProps={{ disabled: running }}
      closable={!running}
      mask={{ closable: false }}
    >
      {running ? (
        <div className="flex flex-col gap-2 py-4">
          <Progress percent={Math.round((progress.done / chosen.length) * 100)} />
          <Typography.Text type="secondary">
            {t('study.generate.reading', { n: progress.done + 1, total: chosen.length, page: progress.title })}
          </Typography.Text>
        </div>
      ) : (
        <div className="flex flex-col gap-5">
          <Typography.Text type="secondary">{t('study.generate.help')}</Typography.Text>
          <div className="flex flex-col gap-2">
            <div className="flex items-center justify-between gap-2">
              <Typography.Text strong>{t('study.generate.pages')}</Typography.Text>
              {pages.length > 1 && (
                <Button type="link" size="small" onClick={() => setPageIds(pageIds.length ? [] : pages.map((p) => p.pageId))}>
                  {t(pageIds.length ? 'study.generate.none' : 'study.generate.all')}
                </Button>
              )}
            </div>
            {pages.length === 0 ? (
              <Typography.Text type="secondary">{t('study.generate.noPages')}</Typography.Text>
            ) : (
              <Checkbox.Group value={pageIds} onChange={(v) => setPageIds(v as string[])} className="flex max-h-64 flex-col flex-nowrap gap-1 overflow-x-hidden overflow-y-auto">
                {pages.map((p) => (
                  <Checkbox key={p.pageId} value={p.pageId}>
                    <span className="flex flex-wrap items-center gap-2">
                      {p.title || t('study.sources.untitled')}
                      {p.changed && <Tag color="gold">{t('study.sources.changed')}</Tag>}
                      {p.versionSeen === null && <Tag>{t('study.sources.neverGenerated')}</Tag>}
                    </span>
                  </Checkbox>
                ))}
              </Checkbox.Group>
            )}
          </div>
          <div className="flex flex-col gap-2">
            <Typography.Text strong>{t('study.generate.kinds')}</Typography.Text>
            <Checkbox.Group
              value={kinds}
              onChange={(v) => setKinds(v as CardKind[])}
              options={CARD_KINDS.map((k) => ({ value: k, label: t(`study.kinds.${k}`) }))}
            />
          </div>
          <div className="flex flex-col gap-2">
            <Typography.Text strong>{t('study.generate.perPage')}</Typography.Text>
            <InputNumber min={1} max={20} value={perPage} onChange={(v) => setPerPage(v ?? 5)} className="w-24" />
          </div>
        </div>
      )}
    </Modal>
  )
}
