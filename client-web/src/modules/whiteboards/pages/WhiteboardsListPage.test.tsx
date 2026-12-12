import { describe, it, expect, beforeAll } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { WHITEBOARDS_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import type { BoardSummaryDto, UserTemplateDto } from '../models'
import { WhiteboardsListPage } from './WhiteboardsListPage'

const board: BoardSummaryDto = {
  id: 'b1', name: 'Roadmap', archived: false, itemCount: 3, createdAt: '2026-12-01T10:00:00Z', updatedAt: null, hasPicture: false, folderId: null,
}
const template: UserTemplateDto = {
  id: 't1', name: 'Retro', itemCount: 2, createdAt: '2026-12-01T10:00:00Z', updatedAt: null, document: { version: 1, items: [] },
}

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('WhiteboardsListPage', () => {
  it('lists the boards with their item count', async () => {
    server.use(
      http.get(`${WHITEBOARDS_BASE}/boards`, () => HttpResponse.json({ success: true, data: [board] })),
      http.get(`${WHITEBOARDS_BASE}/folders`, () => HttpResponse.json({ success: true, data: [] })),
    )
    renderWithProviders(<WhiteboardsListPage />)
    expect(await screen.findByText('Roadmap')).toBeInTheDocument()
    expect(screen.getByText(/3 items/)).toBeInTheDocument()
  })

  it('creates a board from a template, named after it', async () => {
    let sent: unknown
    server.use(
      http.get(`${WHITEBOARDS_BASE}/boards`, () => HttpResponse.json({ success: true, data: [] })),
      http.get(`${WHITEBOARDS_BASE}/folders`, () => HttpResponse.json({ success: true, data: [] })),
      http.get(`${WHITEBOARDS_BASE}/templates/packs`, () => HttpResponse.json({ success: true, data: [] })),
      http.get(`${WHITEBOARDS_BASE}/templates`, () => HttpResponse.json({ success: true, data: [template] })),
      http.post(`${WHITEBOARDS_BASE}/boards`, async ({ request }) => {
        sent = await request.json()
        return HttpResponse.json({ success: true, data: { ...board, id: 'b2', version: 1, document: template.document } })
      }),
    )
    const user = userEvent.setup()
    renderWithProviders(<WhiteboardsListPage />)
    await user.click(await screen.findByRole('button', { name: /New board/ }))
    await user.click(await screen.findByRole('button', { name: /Your templates/ }))
    await user.click(await screen.findByText('Retro'))
    await user.click(screen.getByRole('button', { name: 'Create' }))
    await waitFor(() => expect(sent).toEqual({ name: 'Retro', templateId: 't1', folderId: null }))
  })
})
