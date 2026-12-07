import { useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, Form, Modal, Result, Select, Skeleton, theme } from 'antd'
import { AppstoreAddOutlined, DownloadOutlined } from '@ant-design/icons'
import { useQueryClient } from '@tanstack/react-query'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import type { WidgetKind } from '../models'
import { useItems, useProject } from '../hooks/useProjects'
import { useSavedQueries } from '../hooks/useQueries'
import { useDashboards } from '../hooks/useReports'
import { projectKeys } from '../hooks/queryKeys'
import { getDashboard, updateDashboard } from '../services/reports.service'
import { REPORT_KINDS, defaultConfig, placeNew, reportCsv, reportRequest, specFromParams, specToParams, type ReportSpec } from '../lib/reports'
import { ProjectViews } from '../components/ProjectViews'
import { ItemDrawer } from '../components/ItemDrawer'
import { ReportView } from '../components/reports/ReportView'
import { ReportParams } from '../components/reports/ReportParams'

/** `projects/:key/reports`: one report at a time, its settings in the URL, ready to pin on a dashboard. */
export function ReportsPage() {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [params, setParams] = useSearchParams()
  const { key = '' } = useParams()
  const { data: detail, isLoading, isError } = useProject(key)
  const { data: saved = [] } = useSavedQueries(key)
  const { data: items = [] } = useItems(key)
  const [pinning, setPinning] = useState(false)
  const spec = specFromParams(params)
  const openKey = params.get('item')

  const show = (next: ReportSpec) => setParams(new URLSearchParams(specToParams(next)))
  const openItem = (itemKey: string | null) =>
    setParams((p) => {
      if (itemKey) p.set('item', itemKey)
      else p.delete('item')
      return p
    })

  if (isError) return <Result status="404" title={t('projects.projects.notFound')} extra={<Link to="/projects">{t('nav.projects')}</Link>} />
  if (isLoading || !detail) return <Skeleton active />
  const panel = { border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-col gap-3">
        <PageHeading title={detail.project.name} description={t('projects.reports.subtitle')} />
        <ProjectViews projectKey={key} current="reports" />
      </div>

      <div className="flex flex-col gap-3 rounded-xl p-4" style={panel}>
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Select
            className="min-w-56"
            value={spec.kind}
            onChange={(kind: WidgetKind) => show({ kind, config: defaultConfig(kind) })}
            options={REPORT_KINDS.map((k) => ({ value: k, label: t(`projects.reports.kinds.${k}`) }))}
          />
          <div className="flex gap-2">
            <ExportButton projectKey={key} spec={spec} />
            <Button type="primary" icon={<AppstoreAddOutlined />} onClick={() => setPinning(true)}>
              {t('projects.reports.addToDashboard')}
            </Button>
          </div>
        </div>
        <ReportParams projectKey={key} detail={detail} saved={saved} spec={spec} onChange={(config) => show({ ...spec, config })} />
      </div>

      <div className="h-[420px] rounded-xl p-4" style={panel}>
        <ReportView projectKey={key} spec={spec} saved={saved} onOpen={openItem} />
      </div>

      {pinning && <PinModal projectKey={key} spec={spec} onClose={() => setPinning(false)} />}
      <ItemDrawer itemKey={openKey} detail={detail} items={items} onClose={() => openItem(null)} onOpen={openItem} />
    </div>
  )
}

/** Downloads the numbers the chart shows (from the same cached request). */
function ExportButton({ projectKey, spec }: { projectKey: string; spec: ReportSpec }) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const { timeZone } = usePreferences()
  const request = reportRequest(spec, todayIn(timeZone).format('YYYY-MM-DD'))
  if (request.method === 'run') return null
  const download = () => {
    const csv = reportCsv(queryClient.getQueryData(projectKeys.report(projectKey, request)))
    if (!csv) return
    const url = URL.createObjectURL(new Blob(['﻿', csv], { type: 'text/csv;charset=utf-8' }))
    const a = document.createElement('a')
    a.href = url
    a.download = `${projectKey}-${spec.kind}.csv`
    a.click()
    URL.revokeObjectURL(url)
  }
  return (
    <Button icon={<DownloadOutlined />} onClick={download}>
      {t('projects.reports.exportCsv')}
    </Button>
  )
}

/** Adds the report as a widget at the bottom of one of my dashboards. */
function PinModal({ projectKey, spec, onClose }: { projectKey: string; spec: ReportSpec; onClose: () => void }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const queryClient = useQueryClient()
  const { data: dashboards = [] } = useDashboards(projectKey)
  const [id, setId] = useState<string>()
  const [saving, setSaving] = useState(false)

  async function pin() {
    if (!id) return
    setSaving(true)
    try {
      const dashboard = await getDashboard(projectKey, id)
      const widget = { id: '', kind: spec.kind, title: null, config: spec.config, ...placeNew(dashboard.widgets, 6, 4) }
      await updateDashboard(projectKey, id, { name: dashboard.name, isShared: dashboard.isShared, widgets: [...dashboard.widgets, widget] })
      await queryClient.invalidateQueries({ queryKey: projectKeys.dashboards(projectKey) })
      message.success(t('projects.reports.pinned', { name: dashboard.name }))
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.reports.pinError')))
    } finally {
      setSaving(false)
    }
  }

  const mine = dashboards.filter((d) => d.isMine)
  return (
    <Modal open title={t('projects.reports.addToDashboard')} okText={t('projects.reports.add')} okButtonProps={{ disabled: !id }} confirmLoading={saving} onOk={pin} onCancel={onClose}>
      <Form layout="vertical">
        <Form.Item label={t('projects.dashboards.dashboard')} extra={mine.length === 0 ? <Link to={`/projects/${projectKey}/dashboards`}>{t('projects.reports.noDashboards')}</Link> : undefined}>
          <Select value={id} onChange={setId} options={mine.map((d) => ({ value: d.id, label: d.name }))} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
