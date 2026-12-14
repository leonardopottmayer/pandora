import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Modal, Radio, Select, Switch } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { useFolders } from '@/modules/notes/hooks/useFolders'
import { useSpaces } from '@/modules/notes/hooks/useSpaces'
import { usePageTree } from '@/modules/notes/hooks/usePages'
import { useAddSource } from '../hooks/useStudy'

/** Picks a Notes folder or page for a topic to study. */
export function SourceFormModal({ open, topicId, onClose }: { open: boolean; topicId: string; onClose: () => void }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [kind, setKind] = useState<'folder' | 'page'>('folder')
  const [notesId, setNotesId] = useState<string>()
  const [includeChildren, setIncludeChildren] = useState(true)
  const folders = useFolders()
  const pages = usePageTree()
  const add = useAddSource()
  const spaces = useSpaces()
  // Folders of different spaces can share a name; the space tells them apart.
  const space = (id: string) => ((spaces.data?.length ?? 0) > 1 ? ` · ${spaces.data!.find((x) => x.id === id)?.name ?? ''}` : '')

  const options =
    kind === 'folder'
      ? (folders.data ?? []).map((f) => ({ value: f.id, label: f.name + space(f.spaceId) }))
      : (pages.data ?? []).filter((p) => !p.isTemplate).map((p) => ({ value: p.id, label: (p.title || t('study.sources.untitled')) + space(p.spaceId) }))

  async function submit() {
    if (!notesId) return
    try {
      await add.mutateAsync({ topicId, body: { kind, notesId, includeChildren } })
      message.success(t('study.sources.added'))
      setNotesId(undefined)
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('study.sources.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={t('study.sources.newTitle')}
      onCancel={onClose}
      onOk={submit}
      okButtonProps={{ loading: add.isPending, disabled: !notesId }}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
    >
      <div className="flex flex-col gap-4">
        <Radio.Group
          value={kind}
          onChange={(e) => { setKind(e.target.value); setNotesId(undefined) }}
          options={[{ value: 'folder', label: t('study.sources.folder') }, { value: 'page', label: t('study.sources.page') }]}
          optionType="button"
        />
        <Select
          showSearch={{ optionFilterProp: 'label' }}
          value={notesId}
          onChange={setNotesId}
          loading={folders.isLoading || pages.isLoading}
          options={options}
          placeholder={t(kind === 'folder' ? 'study.sources.pickFolder' : 'study.sources.pickPage')}
          aria-label={t(kind === 'folder' ? 'study.sources.pickFolder' : 'study.sources.pickPage')}
        />
        <label className="flex cursor-pointer items-center gap-2">
          <Switch size="small" checked={includeChildren} onChange={setIncludeChildren} />
          {t(kind === 'folder' ? 'study.sources.withSubfolders' : 'study.sources.withSubpages')}
        </label>
      </div>
    </Modal>
  )
}
