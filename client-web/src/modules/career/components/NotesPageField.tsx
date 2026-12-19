import { useTranslation } from 'react-i18next'
import { App, Button, Form, Select, Space, Tooltip } from 'antd'
import { ExportOutlined, PlusOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { useFolders } from '@/modules/notes/hooks/useFolders'
import { useCreatePage, usePageTree } from '@/modules/notes/hooks/usePages'

/** The folder a new page goes in when the user has one with this name; never required. */
const SUGGESTED_FOLDER = 'carreira'

/**
 * Links a Notes page with the long text: pick one, or create one named after the record (in a "Carreira"
 * folder when there is one, else in the default space). A page deleted later shows as missing.
 */
export function NotesPageField({ value, onChange, titleField, id }: { value?: string | null; onChange?: (id: string | null) => void; titleField: string; id?: string }) {
  const title: string = Form.useWatch(titleField, Form.useFormInstance()) ?? ''
  const { t } = useTranslation()
  const { message } = App.useApp()
  const pages = usePageTree()
  const folders = useFolders()
  const create = useCreatePage()

  const options = (pages.data ?? []).filter((p) => !p.isTemplate).map((p) => ({ value: p.id, label: p.title || t('career.notes.untitled') }))
  if (value && pages.data && !options.some((o) => o.value === value)) options.unshift({ value, label: t('career.notes.missing') })

  async function createPage() {
    const folder = folders.data?.find((f) => f.name.trim().toLowerCase() === SUGGESTED_FOLDER)
    try {
      const page = await create.mutateAsync({ title: title.trim() || t('career.notes.untitled'), folderId: folder?.id ?? null, spaceId: folder?.spaceId ?? null })
      onChange?.(page.id)
      message.success(t('career.notes.created'))
    } catch (err) {
      message.error(toErrorMessage(err, t('career.notes.createError')))
    }
  }

  return (
    <Space.Compact className="w-full">
      <Select
        id={id}
        allowClear
        value={value ?? undefined}
        onChange={(v) => onChange?.(v ?? null)}
        loading={pages.isLoading}
        showSearch={{ optionFilterProp: 'label' }}
        placeholder={t('career.notes.pick')}
        options={options}
      />
      <Tooltip title={t('career.notes.create')}>
        <Button icon={<PlusOutlined />} loading={create.isPending} onClick={() => void createPage()} aria-label={t('career.notes.create')} />
      </Tooltip>
      {value && (
        <Tooltip title={t('career.notes.open')}>
          <Button icon={<ExportOutlined />} href={`/notes/${value}`} target="_blank" aria-label={t('career.notes.open')} />
        </Tooltip>
      )}
    </Space.Compact>
  )
}
