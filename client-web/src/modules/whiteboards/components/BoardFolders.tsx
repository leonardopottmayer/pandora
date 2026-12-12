import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Modal, TreeSelect } from 'antd'
import type { FolderDto } from '../models'

const ROOT = 'root'

type Option = { value: string; title: string; children: Option[] }

/** "Move to…": picks the folder a board or folder goes to; `exclude` hides a moving folder and what is inside it. */
export function MoveToFolderModal({ folders, current, exclude, saving, onSubmit, onClose }: {
  folders: FolderDto[]
  current: string | null
  exclude?: string
  saving: boolean
  onSubmit: (folderId: string | null) => void
  onClose: () => void
}) {
  const { t } = useTranslation()
  const [target, setTarget] = useState(current)
  const children = (parent: string | null): Option[] =>
    folders.filter((f) => f.parentId === parent && f.id !== exclude).map((f) => ({ value: f.id, title: f.name, children: children(f.id) }))
  return (
    <Modal
      open
      title={t('whiteboards.folders.moveTo')}
      okText={t('whiteboards.folders.move')}
      cancelText={t('common.cancel')}
      confirmLoading={saving}
      okButtonProps={{ disabled: target === current }}
      onOk={() => onSubmit(target)}
      onCancel={onClose}
      destroyOnHidden
    >
      <TreeSelect
        className="w-full"
        treeDefaultExpandAll
        value={target ?? ROOT}
        treeData={[{ value: ROOT, title: t('whiteboards.folders.root'), children: children(null) }]}
        onChange={(v: string) => setTarget(v === ROOT ? null : v)}
      />
    </Modal>
  )
}
