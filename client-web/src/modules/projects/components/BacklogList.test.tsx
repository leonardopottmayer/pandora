import { beforeAll, describe, expect, it } from 'vitest'
import { fireEvent, screen, waitFor } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import i18n from '@/i18n'
import { TEST_API_BASE } from '@/test/constants'
import { server } from '@/test/msw/server'
import { renderWithProviders } from '@/test/utils'
import type { BacklogItemDto, ProjectDetailDto } from '../models'
import { BacklogList } from './BacklogList'

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

const detail = {
  project: { key: 'PAN', role: 'member' },
  levels: [],
  fields: [],
  types: [{ id: 'story', name: 'Story', color: '#13c2c2', states: [{ id: 'new', name: 'New', color: '#8c8c8c', category: 'proposed', position: 0 }] }],
} as unknown as ProjectDetailDto

const row = (n: number): BacklogItemDto => ({
  id: `i${n}`,
  key: `PAN-${n}`,
  title: `Story ${n}`,
  itemTypeId: 'story',
  stateId: 'new',
  rank: String(n),
  iterationId: null,
  assigneeId: null,
  storyPoints: n,
  remainingWork: null,
  parentId: null,
  parentKey: null,
  version: 1,
})

describe('BacklogList', () => {
  it('ranks a row dropped lower right after the row it lands on', async () => {
    const sent: unknown[] = []
    server.use(
      http.post(`${TEST_API_BASE}/api/v1.0/projects/items/PAN-1/rank`, async ({ request }) => {
        sent.push(await request.json())
        return HttpResponse.json({ success: true, data: { rank: '2m' } })
      }),
      http.get(`${TEST_API_BASE}/api/v1.0/projects/*`, () => HttpResponse.json({ success: true, data: null })),
    )
    renderWithProviders(
      <BacklogList items={[row(1), row(2), row(3)]} detail={detail} iterations={[]} emptyText="Empty" onOpen={() => {}} />,
    )

    const tr = (text: string) => screen.getByText(text).closest('tr')!
    fireEvent.dragStart(tr('Story 1'), { dataTransfer: { setData: () => {} } })
    fireEvent.dragOver(tr('Story 2'))
    fireEvent.drop(tr('Story 2'))

    await waitFor(() => expect(sent).toEqual([{ afterKey: 'PAN-2', beforeKey: 'PAN-3' }]))
  })
})
