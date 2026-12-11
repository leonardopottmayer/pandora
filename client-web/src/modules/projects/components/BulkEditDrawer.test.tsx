import { beforeAll, describe, expect, it, vi } from 'vitest'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import i18n from '@/i18n'
import { TEST_API_BASE } from '@/test/constants'
import { server } from '@/test/msw/server'
import { renderWithProviders } from '@/test/utils'
import type { ProjectDetailDto } from '../models'
import { BulkEditDrawer } from './BulkEditDrawer'

vi.mock('@/modules/identity/context/auth-context', () => ({ useAuth: () => ({ user: { id: 'me', name: 'Me' } }) }))

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

const state = (id: string, name: string) => ({ id, name, color: '#8c8c8c', category: 'proposed' as const, position: 0 })

const detail = {
  project: { key: 'PAN', role: 'admin' },
  levels: [],
  fields: [],
  types: [
    { id: 'bug', name: 'Bug', states: [state('new', 'New'), state('done', 'Done')], transitions: [], fields: [] },
    { id: 'task', name: 'Task', states: [state('todo', 'To do')], transitions: [], fields: [] },
  ],
} as unknown as ProjectDetailDto

const lastDropdown = () => within([...document.querySelectorAll<HTMLElement>('.ant-select-dropdown')].at(-1)!)

function capture(response: () => Response) {
  const sent: unknown[] = []
  server.use(
    http.post(`${TEST_API_BASE}/api/v1.0/projects/PAN/items/bulk`, async ({ request }) => {
      sent.push(await request.json())
      return response()
    }),
    http.get(`${TEST_API_BASE}/api/v1.0/projects/PAN/:list`, () => HttpResponse.json({ success: true, data: [] })),
  )
  return sent
}

describe('BulkEditDrawer', () => {
  it('sends only what was filled in, a cleared field in the clear list, and reports the count', async () => {
    const sent = capture(() => HttpResponse.json({ success: true, data: { updated: 2 } }))
    renderWithProviders(
      <BulkEditDrawer open detail={detail} items={[{ key: 'PAN-1', itemTypeId: 'bug' }, { key: 'PAN-2', itemTypeId: 'bug' }]} onClose={() => {}} onDone={() => {}} />,
    )

    expect(screen.getByText('2 items selected. Only what you fill in changes.')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('combobox', { name: 'State' }))
    await userEvent.click(lastDropdown().getByText('Done'))
    await userEvent.click(screen.getByRole('combobox', { name: 'Priority' }))
    await userEvent.click(lastDropdown().getByTitle('Clear'))
    await userEvent.click(screen.getByRole('button', { name: 'Apply' }))

    await waitFor(() => expect(sent).toEqual([{ itemKeys: ['PAN-1', 'PAN-2'], changes: { stateId: 'done' }, clear: ['priority'] }]))
    expect(await screen.findByText('2 items updated.')).toBeInTheDocument()
  })

  it('hides the state for items of different types and shows the backend’s refusal', async () => {
    const sent = capture(() =>
      HttpResponse.json(
        { success: false, errorCode: 'Items.BulkFailed', errorMessage: 'PAN-2: the iteration is closed.', fieldErrors: null, traceId: null },
        { status: 422 },
      ),
    )
    renderWithProviders(
      <BulkEditDrawer open detail={detail} items={[{ key: 'PAN-1', itemTypeId: 'bug' }, { key: 'PAN-2', itemTypeId: 'task' }]} onClose={() => {}} onDone={() => {}} />,
    )

    expect(screen.queryByRole('combobox', { name: 'State' })).not.toBeInTheDocument()
    expect(screen.getByText("The items have different types, so their state can't change together.")).toBeInTheDocument()

    // Nothing filled in: nothing is sent.
    await userEvent.click(screen.getByRole('button', { name: 'Apply' }))
    expect(await screen.findByText('Choose something to change.')).toBeInTheDocument()
    expect(sent).toEqual([])

    await userEvent.click(screen.getByRole('combobox', { name: 'Assignee' }))
    await userEvent.click(lastDropdown().getByTitle('Clear'))
    await userEvent.click(screen.getByRole('button', { name: 'Apply' }))
    expect(await screen.findByText('PAN-2: the iteration is closed.')).toBeInTheDocument()
    expect(sent).toEqual([{ itemKeys: ['PAN-1', 'PAN-2'], changes: {}, clear: ['assignee'] }])
  })
})
