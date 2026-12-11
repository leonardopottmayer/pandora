import { useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Checkbox, ColorPicker, Drawer, Form, Grid, Input, Select, Switch, Tabs } from 'antd'
import type { Color } from 'antd/es/color-picker'
import { HIDEABLE_FIELDS, type ItemTypeDto, type ProjectDetailDto } from '../../models'
import { useCreateType, useUpdateType } from '../../hooks/useProjects'
import { RichTextEditor } from '../RichTextEditor'
import { useProcessActions } from './useProcessActions'
import { TypeStatesEditor, TypeTransitionsEditor } from './TypeWorkflowEditor'
import { TypeFieldsEditor } from './TypeFieldsEditor'

interface TypeEditorDrawerProps {
  detail: ProjectDetailDto
  /** A type's id, `new` for a new one, null when closed. */
  typeId: string | 'new' | null
  onClose: () => void
  /** A new type was saved: the drawer goes on editing it, with its states, transitions and fields. */
  onCreated: (id: string) => void
}

/** One item type: what it is, its workflow and the custom fields its form shows. */
export function TypeEditorDrawer({ detail, typeId, onClose, onCreated }: TypeEditorDrawerProps) {
  const { t } = useTranslation()
  const screens = Grid.useBreakpoint()
  const type = detail.types.find((x) => x.id === typeId)

  return (
    <Drawer
      open={!!typeId}
      onClose={onClose}
      size={screens.lg ? 720 : '100%'}
      destroyOnHidden
      title={type?.name ?? t('projects.process.newType')}
    >
      {typeId === 'new' ? (
        <TypeGeneralForm key="new" detail={detail} type={undefined} onCreated={onCreated} />
      ) : (
        type && (
          <Tabs
            items={[
              { key: 'general', label: t('projects.process.general'), children: <TypeGeneralForm key={type.id} detail={detail} type={type} onCreated={onCreated} /> },
              { key: 'states', label: t('projects.process.states'), children: <TypeStatesEditor projectKey={detail.project.key} type={type} /> },
              { key: 'transitions', label: t('projects.process.transitions'), children: <TypeTransitionsEditor projectKey={detail.project.key} type={type} /> },
              { key: 'fields', label: t('projects.process.fields'), children: <TypeFieldsEditor detail={detail} type={type} /> },
            ]}
          />
        )
      )}
    </Drawer>
  )
}

interface GeneralForm {
  name: string
  icon?: string
  color: string | Color
  backlogLevelId: string
  allowedParentTypeIds: string[]
  hiddenSystemFields: string[]
  isEnabled: boolean
}

function TypeGeneralForm({ detail, type, onCreated }: { detail: ProjectDetailDto; type: ItemTypeDto | undefined; onCreated: (id: string) => void }) {
  const { t } = useTranslation()
  const { run } = useProcessActions()
  const create = useCreateType()
  const update = useUpdateType()
  const template = useRef(type?.descriptionTemplate ?? null)
  const key = detail.project.key
  const levels = [...detail.levels].sort((a, b) => a.position - b.position)

  async function save(v: GeneralForm) {
    const body = {
      name: v.name.trim(),
      icon: v.icon?.trim() || null,
      color: typeof v.color === 'string' ? v.color : v.color.toHexString(),
      backlogLevelId: v.backlogLevelId,
      allowedParentTypeIds: v.allowedParentTypeIds ?? [],
      descriptionTemplate: template.current,
      hiddenSystemFields: v.hiddenSystemFields ?? [],
    }
    if (type) {
      await run(() => update.mutateAsync({ key, id: type.id, body: { ...body, isEnabled: v.isEnabled } }), t('projects.process.saved'))
      return
    }
    let created: ItemTypeDto | undefined
    if (await run(async () => (created = await create.mutateAsync({ key, body })), t('projects.process.saved'))) onCreated(created!.id)
  }

  return (
    <Form<GeneralForm>
      layout="vertical"
      onFinish={save}
      initialValues={{
        name: type?.name,
        icon: type?.icon ?? undefined,
        color: type?.color ?? '#1677ff',
        backlogLevelId: type?.backlogLevelId ?? levels.find((l) => l.kind === 'requirement')?.id,
        allowedParentTypeIds: type?.allowedParentTypeIds ?? [],
        hiddenSystemFields: type?.hiddenSystemFields ?? [],
        isEnabled: type?.isEnabled ?? true,
      }}
    >
      <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
        <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
          <Input maxLength={60} autoFocus={!type} />
        </Form.Item>
        <Form.Item name="backlogLevelId" label={t('projects.process.level')} rules={[{ required: true }]}>
          <Select options={levels.map((l) => ({ value: l.id, label: l.name }))} />
        </Form.Item>
        <Form.Item name="color" label={t('projects.process.color')}>
          <ColorPicker format="hex" showText />
        </Form.Item>
        <Form.Item name="icon" label={t('projects.process.icon')} extra={t('projects.process.iconHint')}>
          <Input maxLength={40} />
        </Form.Item>
      </div>
      <Form.Item name="allowedParentTypeIds" label={t('projects.process.parents')}>
        <Select
          mode="multiple"
          allowClear
          showSearch={{ optionFilterProp: 'label' }}
          options={detail.types.filter((x) => x.id !== type?.id).map((x) => ({ value: x.id, label: x.name }))}
        />
      </Form.Item>
      <Form.Item name="hiddenSystemFields" label={t('projects.process.hiddenFields')} extra={t('projects.process.hiddenFieldsHint')}>
        <Checkbox.Group className="grid grid-cols-1 gap-1 sm:grid-cols-3" options={HIDEABLE_FIELDS.map((f) => ({ value: f, label: t(`projects.fields.${f}`) }))} />
      </Form.Item>
      <Form.Item label={t('projects.process.descriptionTemplate')} extra={t('projects.process.descriptionTemplateHint')}>
        <RichTextEditor docId={`type-${type?.id ?? 'new'}-template`} value={type?.descriptionTemplate} minHeight={80} onChange={(json) => (template.current = json)} />
      </Form.Item>
      {type && (
        <Form.Item name="isEnabled" label={t('projects.process.enabled')} extra={t('projects.process.enabledHint')}>
          <Switch />
        </Form.Item>
      )}
      <div className="flex justify-end">
        <Button type="primary" htmlType="submit" loading={create.isPending || update.isPending}>
          {t('common.save')}
        </Button>
      </div>
    </Form>
  )
}
