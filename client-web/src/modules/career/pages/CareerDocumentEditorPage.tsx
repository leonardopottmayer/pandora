import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate, useParams } from 'react-router-dom'
import { Alert, App, Button, Checkbox, Form, Input, Modal, Popconfirm, Result, Select, Spin } from 'antd'
import { BulbOutlined, PrinterOutlined, ReloadOutlined, SaveOutlined, UndoOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import {
  ACHIEVEMENT_LANGUAGES, RESUME_TEMPLATES, type AchievementLanguage, type DocumentContent, type DocumentDto, type DocumentWarning, type ResumeTemplate,
  type RuleProfileDto, type RuleSet,
} from '../models'
import * as service from '../services/career.service'
import {
  useAchievements, useCareerWrites, useCompanies, useCredentials, useDocumentCheck, useDocuments, useGenerateDocument, usePositions, useProfile,
  useRefineDocument, useRuleProfiles, useTechnologies,
} from '../hooks/useCareer'
import { assembleResume, pagesFor, type ResumeSources } from '../lib/resume'
import { optional } from '../lib/forms'
import { ResumePreview } from '../components/ResumePreview'
import { DocumentSectionsEditor } from '../components/DocumentSectionsEditor'

const PREVIEW_SCALE = 0.62

interface Meta {
  title: string
  ruleProfileId?: string
  templateKey: ResumeTemplate
  language: AchievementLanguage
  target?: string
  note?: string
}

/** The rules a profile gives a document: the profile less its id (JSON drops the undefined). */
const toRules = (p: RuleProfileDto): RuleSet => ({ ...p, id: undefined }) as RuleSet

/**
 * The resume editor (spec §9.2) at `/carreira/documentos/:id` (`novo` for a new one): waits for the data, then hands a
 * starting point to the editor, keyed by document so switching documents starts fresh.
 */
export function CareerDocumentEditorPage() {
  const { t, i18n } = useTranslation()
  const { id = 'novo' } = useParams()
  const documents = useDocuments()
  const profiles = useRuleProfiles()
  const profile = useProfile()
  const positions = usePositions()
  const companies = useCompanies()
  const achievements = useAchievements()
  const technologies = useTechnologies()
  const credentials = useCredentials()
  const loading = [documents, profiles, profile, positions, companies, achievements, technologies, credentials].some((q) => q.isLoading)
  if (loading) return <Spin />

  const sources: ResumeSources = {
    profile: profile.data, positions: positions.data ?? [], companies: companies.data ?? [], achievements: achievements.data ?? [],
    technologies: technologies.data ?? [], credentials: credentials.data ?? [],
  }
  const document = id === 'novo' ? null : documents.data?.find((d) => d.id === id)
  if (id !== 'novo' && !document) return <Result status="404" title={t('career.documents.notFound')} />

  const language: AchievementLanguage = document?.language ?? (i18n.language.startsWith('pt') ? 'pt-BR' : 'en')
  return (
    <DocumentEditor
      key={id}
      document={document ?? null}
      profiles={profiles.data ?? []}
      sources={sources}
      initialMeta={document
        ? { title: document.title, ruleProfileId: document.ruleProfileId ?? undefined, templateKey: document.templateKey ?? 'classic', language: document.language,
            target: document.target ?? undefined, note: document.note ?? undefined }
        : { title: t('career.documents.defaultTitle'), templateKey: 'classic', language }}
      initialContent={document?.content ?? assembleResume(sources, null, language)}
    />
  )
}

function DocumentEditor({ document, profiles, sources, initialMeta, initialContent }: {
  document: DocumentDto | null; profiles: RuleProfileDto[]; sources: ResumeSources; initialMeta: Meta; initialContent: DocumentContent
}) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const navigate = useNavigate()
  const [form] = Form.useForm<Meta>()
  const [content, setContent] = useState(initialContent)
  const [settled, setSettled] = useState(initialContent)
  const [height, setHeight] = useState(0)
  const sheet = useRef<HTMLDivElement>(null)
  const { save } = useCareerWrites(service.documents)
  const generate = useGenerateDocument()
  const refine = useRefineDocument()
  const [origin, setOrigin] = useState<'manual' | 'ai'>(document?.origin ?? 'manual')
  const [previous, setPrevious] = useState<DocumentContent | null>(null)
  const [instruction, setInstruction] = useState('')
  const [generating, setGenerating] = useState(false)
  const [extra, setExtra] = useState('')
  const [includePages, setIncludePages] = useState(false)
  const profileId = Form.useWatch('ruleProfileId', form) ?? initialMeta.ruleProfileId
  const template = Form.useWatch('templateKey', form) ?? initialMeta.templateKey
  const language = Form.useWatch('language', form) ?? initialMeta.language

  // The saved copy while the profile is the same; another profile's rules once it changes.
  const chosen = profiles.find((p) => p.id === profileId)
  const rules: RuleSet | null = document && profileId === document.ruleProfileId ? document.rules : chosen ? toRules(chosen) : null

  const edit = (change: (draft: DocumentContent) => void) =>
    setContent((current) => {
      const next = structuredClone(current)
      change(next)
      return next
    })

  // The backend checks the content once typing pauses.
  useEffect(() => {
    const timer = setTimeout(() => setSettled(content), 600)
    return () => clearTimeout(timer)
  }, [content])
  const check = useDocumentCheck(settled, rules)

  // The page count comes from the rendered sheet, at print size.
  useEffect(() => {
    const node = sheet.current
    if (!node || typeof ResizeObserver === 'undefined') return
    const observer = new ResizeObserver(() => setHeight(node.offsetHeight))
    observer.observe(node)
    return () => observer.disconnect()
  }, [template])
  const pages = pagesFor(height)

  const warnings: DocumentWarning[] = [
    ...(check.data ?? []),
    ...(rules?.maxPages && pages > rules.maxPages ? [{ rule: 'max-pages' as const, subject: String(rules.maxPages), count: pages }] : []),
  ]

  /** Replaces the content with the AI's, keeping one level of undo. */
  function replace(next: DocumentContent) {
    setPrevious(content)
    setContent(next)
    setOrigin('ai')
  }

  async function runGenerate() {
    const meta = form.getFieldsValue()
    try {
      const result = await generate.mutateAsync({
        ruleProfileId: meta.ruleProfileId ?? null, language: meta.language, target: optional(meta.target), instructions: optional(extra),
        includeNotesPages: includePages,
      })
      replace(result.content)
      setGenerating(false)
    } catch (err) {
      message.error(toErrorMessage(err, t('career.documents.aiError')))
    }
  }

  async function runRefine() {
    try {
      const result = await refine.mutateAsync({ content, instruction: instruction.trim(), language, rules })
      replace(result.content)
      setInstruction('')
    } catch (err) {
      message.error(toErrorMessage(err, t('career.documents.aiError')))
    }
  }

  async function submit(meta: Meta) {
    try {
      const saved = await save.mutateAsync({
        id: document?.id,
        body: {
          kind: 'resume', title: meta.title.trim(), note: optional(meta.note), target: optional(meta.target), templateKey: meta.templateKey,
          language: meta.language, ruleProfileId: meta.ruleProfileId ?? null, content, origin,
        },
      })
      message.success(t('career.saved'))
      if (!document) navigate(`/carreira/documentos/${(saved as DocumentDto).id}`, { replace: true })
    } catch (err) {
      message.error(toErrorMessage(err, t('career.saveError')))
    }
  }

  return (
    <div className="flex w-full flex-col gap-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={document ? document.title : t('career.documents.newResume')} description={t('career.documents.editorSubtitle')} />
        <div className="flex flex-wrap gap-2">
          <Button icon={<BulbOutlined />} onClick={() => setGenerating(true)}>{t('career.documents.generate')}</Button>
          <Popconfirm title={t('career.documents.reassembleConfirm')} onConfirm={() => setContent(assembleResume(sources, rules, language))}
            okText={t('career.documents.reassemble')} cancelText={t('common.cancel')}>
            <Button icon={<ReloadOutlined />}>{t('career.documents.reassemble')}</Button>
          </Popconfirm>
          <Button icon={<PrinterOutlined />} onClick={() => window.print()}>{t('career.documents.exportPdf')}</Button>
          <Button type="primary" icon={<SaveOutlined />} loading={save.isPending} onClick={() => form.submit()}>{t('common.save')}</Button>
        </div>
      </div>

      <Form form={form} layout="vertical" initialValues={initialMeta} onFinish={submit} className="grid grid-cols-1 gap-x-3 md:grid-cols-4">
        <Form.Item name="title" label={t('career.documents.title')} className="md:col-span-2"
          rules={[{ required: true, whitespace: true, message: t('career.documents.titleRequired') }]}>
          <Input maxLength={200} />
        </Form.Item>
        <Form.Item name="ruleProfileId" label={t('career.documents.ruleProfile')}>
          <Select allowClear placeholder={t('career.documents.noRules')} options={profiles.map((p) => ({ value: p.id, label: p.name }))} />
        </Form.Item>
        <div className="grid grid-cols-2 gap-x-3">
          <Form.Item name="templateKey" label={t('career.documents.template')}>
            <Select options={RESUME_TEMPLATES.map((k) => ({ value: k, label: t(`career.documents.templates.${k}`) }))} />
          </Form.Item>
          <Form.Item name="language" label={t('career.achievements.language')}>
            <Select options={ACHIEVEMENT_LANGUAGES.map((l) => ({ value: l, label: t(`career.achievements.languages.${l}`) }))} />
          </Form.Item>
        </div>
        <Form.Item name="target" label={t('career.documents.target')} className="md:col-span-2" extra={t('career.documents.targetHelp')}>
          <Input.TextArea maxLength={8000} autoSize={{ minRows: 1, maxRows: 4 }} />
        </Form.Item>
        <Form.Item name="note" label={t('career.documents.note')} className="md:col-span-2">
          <Input.TextArea maxLength={2000} autoSize={{ minRows: 1, maxRows: 4 }} />
        </Form.Item>
      </Form>

      {rules && (warnings.length > 0 ? (
        <Alert type="warning" showIcon title={t('career.documents.warningsTitle', { count: warnings.length })}
          description={<ul className="m-0 pl-4">{warnings.map((w, i) => <li key={i}>{t(`career.documents.warnings.${w.rule}`, { subject: w.subject, count: w.count ?? 0 })}</li>)}</ul>} />
      ) : (
        <Alert type="success" showIcon title={t('career.documents.rulesMet', { name: rules.name })} />
      ))}

      <div className="flex flex-wrap items-center gap-2">
        <Input className="min-w-64 flex-1" value={instruction} maxLength={2000} onChange={(e) => setInstruction(e.target.value)}
          placeholder={t('career.documents.refinePlaceholder')} aria-label={t('career.documents.refine')}
          onPressEnter={() => instruction.trim() && runRefine()} />
        <Button icon={<BulbOutlined />} loading={refine.isPending} disabled={!instruction.trim()} onClick={runRefine}>{t('career.documents.refine')}</Button>
        {previous && (
          <Button icon={<UndoOutlined />} onClick={() => { setContent(previous); setPrevious(null) }}>{t('career.documents.undo')}</Button>
        )}
      </div>

      <Modal open={generating} title={t('career.documents.generate')} onCancel={() => setGenerating(false)} onOk={runGenerate}
        okText={t('career.documents.generateOk')} cancelText={t('common.cancel')} okButtonProps={{ loading: generate.isPending }} destroyOnHidden>
        <p>{t('career.documents.generateHelp')}</p>
        <Input.TextArea value={extra} maxLength={2000} autoSize={{ minRows: 2, maxRows: 6 }} onChange={(e) => setExtra(e.target.value)}
          placeholder={t('career.documents.generateInstructions')} aria-label={t('career.documents.generateInstructions')} />
        <Checkbox className="mt-3" checked={includePages} onChange={(e) => setIncludePages(e.target.checked)}>{t('career.documents.includePages')}</Checkbox>
      </Modal>

      <div className="grid grid-cols-1 items-start gap-6 xl:grid-cols-[minmax(0,1fr)_auto]">
        <DocumentSectionsEditor content={content} edit={edit} achievements={sources.achievements} />
        <div className="xl:sticky xl:top-4">
          <div className="mb-2 text-sm" style={{ color: 'var(--ant-color-text-secondary)' }}>
            {t('career.documents.pages', { count: pages })}
          </div>
          <div className="overflow-hidden rounded-md shadow" style={{ width: `calc(210mm * ${PREVIEW_SCALE})`, height: height ? height * PREVIEW_SCALE : undefined }}>
            <div style={{ transform: `scale(${PREVIEW_SCALE})`, transformOrigin: 'top left' }}>
              <ResumePreview ref={sheet} content={content} template={template} language={language} />
            </div>
          </div>
        </div>
      </div>
    </div>
  )
}
