import { beforeAll, describe, expect, it, vi } from 'vitest'
import { fireEvent, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import i18n from '@/i18n'
import { TEST_API_BASE } from '@/test/constants'
import { server } from '@/test/msw/server'
import { renderWithProviders } from '@/test/utils'
import type { BoardColumnDto, BoardDto, ProjectDetailDto } from '../../models'
import { BoardView } from './BoardView'

vi.mock('@/modules/identity/context/auth-context', () => ({ useAuth: () => ({ user: { id: 'me', name: 'Me' } }) }))

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

const state = (id: string, name: string, position: number) => ({ id, name, color: '#8c8c8c', category: 'proposed' as const, position })

const detail = {
  project: { key: 'PAN', role: 'member' },
  levels: [],
  fields: [],
  types: [
    {
      id: 'story',
      name: 'Story',
      color: '#13c2c2',
      states: [state('active', 'Active', 0), state('resolved', 'Resolved', 1), state('closed', 'Closed', 2)],
      transitions: [
        { fromStateId: 'active', toStateId: 'resolved', reasons: [] },
        { fromStateId: 'resolved', toStateId: 'closed', reasons: ['Shipped', 'Dropped'] },
      ],
      fields: [],
    },
  ],
} as unknown as ProjectDetailDto

const column = (id: string, name: string, position: number, stateId?: string, extra: Partial<BoardColumnDto> = {}): BoardColumnDto => ({
  id,
  parentId: null,
  name,
  color: null,
  wipLimit: null,
  definitionOfDone: null,
  position,
  isLeaf: true,
  mappings: stateId ? [{ itemTypeId: 'story', stateId }] : [],
  cardCount: 0,
  children: [],
  ...extra,
})

const board: BoardDto = {
  id: 'b1',
  projectKey: 'PAN',
  backlogLevelId: 'stories',
  kind: 'kanban',
  name: 'Stories',
  isDefault: true,
  cardFields: ['id', 'storyPoints'],
  columns: [
    column('c-active', 'Active', 0, 'active'),
    column('rollout', 'Rollout', 1, undefined, {
      isLeaf: false,
      wipLimit: 1,
      cardCount: 2,
      children: [
        column('release', 'Production release', 0, 'resolved', { parentId: 'rollout', cardCount: 2 }),
        column('monitoring', 'Post-release monitoring', 1, 'resolved', { parentId: 'rollout' }),
      ],
    }),
    column('c-closed', 'Closed', 2, 'closed'),
  ],
  lanes: [{ id: 'lane', name: 'Default', isDefault: true, position: 0 }],
  cards: [
    {
      itemId: 'i1', key: 'PAN-1', title: 'Ship the cache', itemTypeId: 'story', stateId: 'resolved', columnId: 'release', laneId: 'lane',
      version: 3, rank: '1', assigneeId: null, tags: [], storyPoints: 5, remainingWork: null, dueDate: null, childCount: 0, childDoneCount: 0, custom: {}, styleColor: null,
    },
    {
      itemId: 'i2', key: 'PAN-2', title: 'Warm the cache', itemTypeId: 'story', stateId: 'resolved', columnId: 'release', laneId: 'lane',
      version: 1, rank: '2', assigneeId: null, tags: [], storyPoints: null, remainingWork: null, dueDate: null, childCount: 0, childDoneCount: 0, custom: {}, styleColor: null,
    },
  ],
  unmappedStates: [],
  filter: null,
  styleRules: [],
}

function captureMove() {
  const sent: unknown[] = []
  server.use(
    http.post(`${TEST_API_BASE}/api/v1.0/projects/PAN/boards/b1/move`, async ({ request }) => {
      sent.push(await request.json())
      return HttpResponse.json({ success: true, data: board.cards[0] })
    }),
    http.get(`${TEST_API_BASE}/api/v1.0/projects/*`, () => HttpResponse.json({ success: true, data: null })),
  )
  return sent
}

describe('BoardView', () => {
  it('draws group headers over their leaves with the WIP badge', () => {
    renderWithProviders(<BoardView board={board} detail={detail} onOpen={() => {}} />)

    expect(screen.getByText('Rollout')).toBeInTheDocument()
    expect(screen.getByText('Production release')).toBeInTheDocument()
    expect(screen.getByText('2 of max. 1')).toBeInTheDocument()
    expect(screen.getByText('5 pts')).toBeInTheDocument()
  })

  it('moves a card to the sibling leaf that shares its state by dragging', async () => {
    const sent = captureMove()
    renderWithProviders(<BoardView board={board} detail={detail} onOpen={() => {}} />)

    fireEvent.dragStart(screen.getByText('Ship the cache'), { dataTransfer: { setData: () => {} } })
    fireEvent.drop(screen.getByTestId('cell-monitoring-lane'))

    await waitFor(() => expect(sent).toEqual([{ itemId: 'i1', version: 3, columnId: 'monitoring', laneId: 'lane', reason: null }]))
  })

  it('reorders a card within its column by dropping it on another card', async () => {
    const sent = captureMove()
    renderWithProviders(<BoardView board={board} detail={detail} onOpen={() => {}} />)

    fireEvent.dragStart(screen.getByText('Warm the cache'), { dataTransfer: { setData: () => {} } })
    fireEvent.dragOver(screen.getByText('Ship the cache'))
    fireEvent.drop(screen.getByText('Ship the cache'))

    await waitFor(() =>
      expect(sent).toEqual([{ itemId: 'i2', version: 1, columnId: 'release', laneId: 'lane', reason: null, beforeItemId: 'i1' }]),
    )
  })

  it('asks for the reason the transition offers through the Move to menu', async () => {
    const user = userEvent.setup()
    const sent = captureMove()
    renderWithProviders(<BoardView board={board} detail={detail} onOpen={() => {}} />)

    await user.click(screen.getByRole('button', { name: 'Actions for PAN-1' }))
    await user.click(await screen.findByRole('menuitem', { name: 'Closed' }))
    await user.click(await screen.findByRole('combobox', { name: 'Reason' }))
    await user.click(await screen.findByTitle('Shipped'))
    await user.click(screen.getByRole('button', { name: 'Move' }))

    await waitFor(() => expect(sent).toEqual([{ itemId: 'i1', version: 3, columnId: 'c-closed', laneId: 'lane', reason: 'Shipped' }]))
  })

  it('disables the leaves the workflow does not allow', async () => {
    const user = userEvent.setup()
    renderWithProviders(<BoardView board={board} detail={detail} onOpen={() => {}} />)

    await user.click(screen.getByRole('button', { name: 'Actions for PAN-1' }))
    expect(await screen.findByRole('menuitem', { name: 'Active' })).toHaveAttribute('aria-disabled', 'true')
  })
})
