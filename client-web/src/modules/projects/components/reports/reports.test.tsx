import { beforeAll, describe, expect, it, vi } from 'vitest'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import i18n from '@/i18n'
import { TEST_API_BASE } from '@/test/constants'
import { server } from '@/test/msw/server'
import { renderWithProviders } from '@/test/utils'
import type { DashboardWidget, ProjectDetailDto, SavedQueryDto } from '../../models'
import { WidgetEditor } from './WidgetEditor'
import { DashboardGrid } from './DashboardGrid'

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

const detail = { project: { key: 'PAN' }, levels: [], types: [], fields: [] } as unknown as ProjectDetailDto
const saved = [{ id: 'q1', name: 'My open bugs', query: { filter: null, sort: [], columns: [], groupBy: null, mode: 'flat' } }] as unknown as SavedQueryDto[]
const lastDropdown = () => within([...document.querySelectorAll<HTMLElement>('.ant-select-dropdown')].at(-1)!)
const widget = (patch: Partial<DashboardWidget>): DashboardWidget => ({ id: '', kind: 'burndown', title: null, x: 0, y: 0, w: 6, h: 4, config: { current: true, metric: 'points' }, ...patch })

function emptyApi() {
  server.use(
    http.get(`${TEST_API_BASE}/api/v1.0/projects/PAN/reports/velocity`, () => HttpResponse.json({ success: true, data: { metric: 'points', sprints: [], average: 0 } })),
    http.get(`${TEST_API_BASE}/api/v1.0/projects/PAN/:list`, () => HttpResponse.json({ success: true, data: [] })),
  )
}

describe('WidgetEditor', () => {
  it('saves only once the kind has its saved query, keeping the grid place', async () => {
    emptyApi()
    const onSave = vi.fn()
    renderWithProviders(<WidgetEditor projectKey="PAN" detail={detail} saved={saved} widget={widget({ x: 6, y: 2 })} onSave={onSave} onClose={() => {}} />)

    await userEvent.click(screen.getByRole('combobox', { name: 'Report' }))
    await userEvent.click(lastDropdown().getByText('Query list'))
    expect(screen.getByRole('button', { name: 'Save' })).toBeDisabled()

    await userEvent.click(screen.getByRole('combobox', { name: 'Query' }))
    await userEvent.click(lastDropdown().getByText('My open bugs'))
    await userEvent.type(screen.getByPlaceholderText('Query list'), '  ')
    await userEvent.click(screen.getByRole('button', { name: 'Save' }))

    expect(onSave).toHaveBeenCalledWith(widget({ x: 6, y: 2, kind: 'query-list', title: null, config: { limit: 10, savedQueryId: 'q1' } }))
  })
})

describe('DashboardGrid', () => {
  it('shows each widget with its own state, and moves and sizes it while editing', async () => {
    emptyApi()
    const onChange = vi.fn()
    const widgets = [widget({ id: 'w1', kind: 'velocity', title: 'Speed', config: { count: 6 } })]
    renderWithProviders(<DashboardGrid projectKey="PAN" saved={saved} widgets={widgets} onChange={onChange} />)

    expect(screen.getByText('Speed')).toBeInTheDocument()
    expect(await screen.findByText('No closed sprints yet.')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Move right' }))
    expect(onChange).toHaveBeenLastCalledWith([{ ...widgets[0], x: 1 }])
    await userEvent.click(screen.getByRole('button', { name: 'Taller' }))
    expect(onChange).toHaveBeenLastCalledWith([{ ...widgets[0], h: 5 }])
    await userEvent.click(screen.getByRole('button', { name: 'Delete' }))
    expect(onChange).toHaveBeenLastCalledWith([])
  })

  it('hides the controls outside edit mode', async () => {
    emptyApi()
    renderWithProviders(<DashboardGrid projectKey="PAN" saved={saved} widgets={[widget({ id: 'w1', kind: 'velocity', config: {} })]} />)
    await waitFor(() => expect(screen.getByText('Velocity')).toBeInTheDocument())
    expect(screen.queryByRole('button', { name: 'Move right' })).not.toBeInTheDocument()
  })
})
