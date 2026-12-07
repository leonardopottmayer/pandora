import { beforeAll, describe, expect, it } from 'vitest'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import i18n from '@/i18n'
import { TEST_API_BASE } from '@/test/constants'
import { server } from '@/test/msw/server'
import { renderWithProviders } from '@/test/utils'
import type { ProjectDetailDto, WorkItemDto } from '../models'
import { ItemDetailsTab } from './ItemDetailsTab'

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

const state = (id: string, name: string, position: number) => ({ id, name, color: '#8c8c8c', category: 'proposed' as const, position })

const detail = {
  project: { key: 'PAN', role: 'admin' },
  levels: [],
  fields: [
    { id: 'risk', name: 'Risk', type: 'text', config: {}, position: 0 },
    { id: 'size', name: 'Size', type: 'number', config: {}, position: 1 },
  ],
  types: [
    {
      id: 'spike',
      name: 'Spike',
      color: '#13c2c2',
      isEnabled: true,
      allowedParentTypeIds: [],
      hiddenSystemFields: ['description', 'acceptanceCriteria', 'tags'],
      states: [state('new', 'New', 0), state('active', 'Active', 1), state('done', 'Done', 2)],
      transitions: [
        { fromStateId: 'new', toStateId: 'active', reasons: [] },
        { fromStateId: 'active', toStateId: 'done', reasons: ['Answered', 'Dropped'] },
      ],
      fields: [
        { fieldId: 'risk', isRequired: true, defaultValue: null, position: 0 },
        { fieldId: 'size', isRequired: false, defaultValue: null, position: 1 },
      ],
    },
  ],
} as unknown as ProjectDetailDto

const item = {
  id: 'i1',
  key: 'PAN-1',
  itemTypeId: 'spike',
  parentId: null,
  title: 'Try the cache',
  stateId: 'active',
  reason: null,
  description: null,
  acceptanceCriteria: null,
  tags: ['old'],
  custom: { risk: 'low', size: 3 },
  version: 4,
} as unknown as WorkItemDto

const lastDropdown = () => within([...document.querySelectorAll<HTMLElement>('.ant-select-dropdown')].at(-1)!)

describe('ItemDetailsTab', () => {
  it('offers only the allowed states, asks the move reason and sends only the changed custom values', async () => {
    let sent: Record<string, unknown> | undefined
    server.use(
      http.put(`${TEST_API_BASE}/api/v1.0/projects/items/PAN-1`, async ({ request }) => {
        sent = (await request.json()) as Record<string, unknown>
        return HttpResponse.json(item)
      }),
      http.get(`${TEST_API_BASE}/api/v1.0/projects/PAN/iterations`, () => HttpResponse.json({ success: true, data: [] })),
    )
    renderWithProviders(<ItemDetailsTab item={item} detail={detail} items={[]} readOnly={false} />)

    // The type hides the description and the tags.
    expect(screen.queryByText('Description')).not.toBeInTheDocument()
    expect(screen.queryByRole('combobox', { name: 'Tags' })).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('combobox', { name: 'State' }))
    expect(lastDropdown().queryByText('New')).not.toBeInTheDocument()
    await userEvent.click(lastDropdown().getByText('Done'))

    await userEvent.click(await screen.findByRole('combobox', { name: 'Reason' }))
    await userEvent.click(lastDropdown().getByTitle('Answered'))

    const risk = screen.getByRole('textbox', { name: 'Risk' })
    await userEvent.clear(risk)
    await userEvent.type(risk, 'high')
    await userEvent.click(screen.getByRole('button', { name: 'Save' }))

    await waitFor(() => expect(sent).toBeDefined())
    expect(sent).toMatchObject({ stateId: 'done', reason: 'Answered', tags: ['old'], version: 4 })
    expect(sent!.custom).toEqual({ risk: 'high' })
  })

  it('refuses to save without a required custom field', async () => {
    server.use(http.get(`${TEST_API_BASE}/api/v1.0/projects/PAN/iterations`, () => HttpResponse.json({ success: true, data: [] })))
    renderWithProviders(<ItemDetailsTab item={item} detail={detail} items={[]} readOnly={false} />)

    await userEvent.clear(screen.getByRole('textbox', { name: 'Risk' }))
    await userEvent.click(screen.getByRole('button', { name: 'Save' }))

    expect(await screen.findByText('Fill in Risk.')).toBeInTheDocument()
  })
})
