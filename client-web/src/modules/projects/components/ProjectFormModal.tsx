import { useEffect } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Form, Input, Modal, Radio } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { PROCESS_TEMPLATES, type ProcessTemplate, type ProjectDto } from '../models'
import { useCreateProject, useUpdateProject } from '../hooks/useProjects'

interface ProjectForm {
  key: string
  name: string
  description?: string
  template: ProcessTemplate
}

/** Creates a project (the template is fixed after that) or edits one, its key included: the old key keeps working. */
export function ProjectFormModal({ open, project, onClose }: { open: boolean; project: ProjectDto | null; onClose: () => void }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<ProjectForm>()
  const create = useCreateProject()
  const update = useUpdateProject()
  const navigate = useNavigate()
  const location = useLocation()

  useEffect(() => {
    if (!open) return
    form.resetFields()
    if (project) form.setFieldsValue({ key: project.key, name: project.name, description: project.description ?? undefined, template: project.template })
  }, [open, project, form])

  async function save(values: ProjectForm) {
    const description = values.description?.trim() || null
    try {
      if (project) {
        const key = values.key.trim().toUpperCase()
        const changed = key !== project.key
        await update.mutateAsync({ key: project.key, body: { name: values.name.trim(), description, ...(changed ? { key } : {}) } })
        message.success(t('projects.projects.updated'))
        // The old address still works, but the page should show the new key.
        const prefix = `/projects/${project.key}`
        if (changed && (location.pathname === prefix || location.pathname.startsWith(`${prefix}/`)))
          navigate(`/projects/${key}${location.pathname.slice(prefix.length)}${location.search}`, { replace: true })
      } else {
        await create.mutateAsync({ key: values.key.trim().toUpperCase(), name: values.name.trim(), description, template: values.template })
        message.success(t('projects.projects.created'))
      }
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.projects.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={project ? t('projects.projects.edit') : t('projects.projects.new')}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      confirmLoading={create.isPending || update.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form form={form} layout="vertical" onFinish={save} initialValues={{ template: 'agile' }}>
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          <Form.Item
            name="key"
            label={t('projects.projects.key')}
            extra={
              project
                ? [t('projects.projects.keyChangeHint'), project.previousKeys.length ? t('projects.projects.previousKeys', { keys: project.previousKeys.join(', ') }) : '']
                    .filter(Boolean)
                    .join(' ')
                : t('projects.projects.keyHint')
            }
            normalize={(v: string) => v.toUpperCase()}
            rules={[{ required: true, pattern: /^[A-Z][A-Z0-9]{1,9}$/, message: t('projects.projects.keyRequired') }]}
          >
            <Input maxLength={10} />
          </Form.Item>
          <Form.Item name="name" label={t('projects.projects.name')} rules={[{ required: true, whitespace: true, message: t('projects.projects.nameRequired') }]}>
            <Input maxLength={120} />
          </Form.Item>
        </div>
        {!project && (
          <Form.Item name="template" label={t('projects.projects.template')} extra={t('projects.projects.templateHint')}>
            <Radio.Group
              optionType="button"
              options={PROCESS_TEMPLATES.map((v) => ({ value: v, label: t(`projects.templates.${v}`) }))}
            />
          </Form.Item>
        )}
        <Form.Item name="description" label={t('projects.projects.description')}>
          <Input.TextArea rows={3} maxLength={2000} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
