import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useQuery } from '@tanstack/react-query'
import { App, Button, Checkbox, Empty, Modal, Select, Spin, Typography } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { useFolders } from '@/modules/notes/hooks/useFolders'
import { studyKeys } from '../hooks/queryKeys'
import { useCreateTopic, useSuggestTopics, useWriteStarterPage } from '../hooks/useStudy'
import * as service from '../services/study.service'
import type { TopicDto, TopicSuggestionDto } from '../models'

/** Mounted only while open: each opening asks the AI again. */
interface Props {
  /** Suggest subtopics of this topic; null for the whole tree. */
  parent: TopicDto | null
  onClose: () => void
  onCreated: (topic: TopicDto) => void
}

/** The AI's next topics: the user picks one, which becomes a topic and, if wanted, a first draft page in Notes. */
export function TopicSuggestionsModal({ parent, onClose, onCreated }: Props) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const suggest = useSuggestTopics()
  const create = useCreateTopic()
  const writePage = useWriteStarterPage()
  const folders = useFolders()
  // The page goes, by default, where the parent topic's material already is.
  const parentSources = useQuery({
    queryKey: studyKeys.sources(parent?.id ?? ''),
    queryFn: () => service.listSources(parent!.id),
    enabled: !!parent,
  })
  const [picked, setPicked] = useState<TopicSuggestionDto | null>(null)
  const [withPage, setWithPage] = useState(true)
  // undefined until the user picks: then the parent's first folder applies.
  const [folderChoice, setFolderId] = useState<string | null>()
  const folderId = folderChoice === undefined
    ? parentSources.data?.find((s) => s.kind === 'folder' && s.available)?.notesId ?? null
    : folderChoice
  const { mutate: run } = suggest
  const parentId = parent?.id ?? null

  useEffect(() => run(parentId), [parentId, run])

  async function accept() {
    if (!picked) return
    let topic: TopicDto
    try {
      topic = await create.mutateAsync({ name: picked.name, description: picked.description, parentId })
    } catch (err) {
      message.error(toErrorMessage(err, t('study.topics.saveError')))
      return
    }
    if (withPage) {
      try {
        await writePage.mutateAsync({ topicId: topic.id, folderId })
        message.success(t('study.trails.createdWithPage'))
      } catch (err) {
        // The topic stays; the page can be written by hand in Notes.
        message.warning(toErrorMessage(err, t('study.trails.pageError')))
      }
    } else {
      message.success(t('study.topics.created'))
    }
    onCreated(topic)
  }

  const busy = create.isPending || writePage.isPending

  return (
    <Modal
      open
      title={parent ? t('study.trails.titleFor', { name: parent.name }) : t('study.trails.title')}
      onCancel={busy ? undefined : onClose}
      closable={!busy}
      mask={{ closable: !busy }}
      destroyOnHidden
      footer={picked ? [
        <Button key="back" disabled={busy} onClick={() => setPicked(null)}>{t('common.back')}</Button>,
        <Button key="create" type="primary" loading={busy} onClick={accept}>{t('study.trails.create')}</Button>,
      ] : [
        <Button key="again" icon={<ReloadOutlined />} disabled={suggest.isPending} onClick={() => run(parentId)}>{t('study.trails.again')}</Button>,
      ]}
    >
      {picked ? (
        <div className="flex flex-col gap-4">
          <div>
            <Typography.Text strong>{picked.name}</Typography.Text>
            {picked.description && <Typography.Paragraph type="secondary" className="!mb-0">{picked.description}</Typography.Paragraph>}
          </div>
          <Checkbox checked={withPage} onChange={(e) => setWithPage(e.target.checked)}>{t('study.trails.withPage')}</Checkbox>
          {withPage && (
            <div className="flex flex-col gap-1">
              <Select
                allowClear
                showSearch={{ optionFilterProp: 'label' }}
                value={folderId ?? undefined}
                onChange={(value) => setFolderId(value ?? null)}
                loading={folders.isLoading}
                options={(folders.data ?? []).map((f) => ({ value: f.id, label: f.name }))}
                placeholder={t('study.trails.defaultSpace')}
                aria-label={t('study.trails.folder')}
              />
              <Typography.Text type="secondary" className="text-xs">{t('study.trails.pageHelp')}</Typography.Text>
            </div>
          )}
        </div>
      ) : suggest.isPending ? (
        <div className="flex flex-col items-center gap-2 py-10">
          <Spin />
          <Typography.Text type="secondary">{t('study.trails.thinking')}</Typography.Text>
        </div>
      ) : suggest.isError ? (
        <Empty description={toErrorMessage(suggest.error, t('study.trails.error'))} />
      ) : (
        <ul className="m-0 flex list-none flex-col gap-2 p-0">
          {(suggest.data ?? []).map((s) => (
            <li key={s.name}>
              <button
                type="button"
                onClick={() => setPicked(s)}
                className="flex w-full cursor-pointer flex-col items-start gap-0.5 rounded-lg border border-solid border-[var(--ant-color-border-secondary)] bg-transparent p-3 text-left hover:border-[var(--ant-color-primary)]"
              >
                <Typography.Text strong>{s.name}</Typography.Text>
                {s.description && <Typography.Text type="secondary" className="text-sm">{s.description}</Typography.Text>}
                {s.reason && <Typography.Text type="secondary" className="text-xs italic">{s.reason}</Typography.Text>}
              </button>
            </li>
          ))}
        </ul>
      )}
    </Modal>
  )
}
