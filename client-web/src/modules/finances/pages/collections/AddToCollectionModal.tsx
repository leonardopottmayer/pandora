import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Modal, Select } from 'antd'
import { PlusOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { useAddCollectionTransactions, useCollections } from '../../hooks/useCollections'
import { CollectionFormModal } from './CollectionFormModal'

/** Puts the chosen transactions in one collection, which can be created on the spot. Mount it to open it. */
export function AddToCollectionModal({
  transactionIds,
  onClose,
  onAdded,
}: {
  transactionIds: string[]
  onClose: () => void
  onAdded: () => void
}) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { data: collections, isLoading } = useCollections()
  const add = useAddCollectionTransactions()
  const [collectionId, setCollectionId] = useState<string>()
  const [creating, setCreating] = useState(false)

  async function handleAdd() {
    if (!collectionId) return
    try {
      const count = await add.mutateAsync({ id: collectionId, transactionIds })
      message.success(t(count > 0 ? 'finances.collections.added' : 'finances.collections.alreadyIn', { count }))
      onAdded()
    } catch (err) {
      message.error(toErrorMessage(err, t('finances.collections.linkError')))
    }
  }

  return (
    <Modal
      open
      title={t('finances.collections.addTitle', { count: transactionIds.length })}
      onCancel={onClose}
      onOk={() => void handleAdd()}
      okButtonProps={{ loading: add.isPending, disabled: !collectionId }}
      okText={t('finances.collections.add')}
      cancelText={t('common.cancel')}
    >
      <div className="flex flex-col items-start gap-2">
        <Select
          className="w-full"
          showSearch={{ optionFilterProp: 'label' }}
          aria-label={t('finances.collections.selectOne')}
          placeholder={t('finances.collections.selectOne')}
          loading={isLoading}
          value={collectionId}
          onChange={setCollectionId}
          options={(collections ?? []).map((c) => ({ value: c.id, label: c.name }))}
        />
        <Button type="link" className="!px-0" icon={<PlusOutlined />} onClick={() => setCreating(true)}>
          {t('finances.collections.new')}
        </Button>
      </div>
      <CollectionFormModal open={creating} onClose={() => setCreating(false)} onCreated={(c) => setCollectionId(c.id)} />
    </Modal>
  )
}
