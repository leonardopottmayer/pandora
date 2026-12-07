import { beforeAll, describe, expect, it } from 'vitest'
import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import i18n from '@/i18n'
import { TEST_API_BASE } from '@/test/constants'
import { server } from '@/test/msw/server'
import { renderWithProviders } from '@/test/utils'
import type { ItemTypeDto } from '../../models'
import { TypeTransitionsEditor } from './TypeWorkflowEditor'

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

const state = (id: string, name: string, position: number) => ({ id, name, color: '#8c8c8c', category: 'proposed' as const, position })
const type = {
  id: 'spike',
  states: [state('new', 'New', 0), state('done', 'Done', 1)],
  transitions: [],
} as unknown as ItemTypeDto

describe('TypeTransitionsEditor', () => {
  it('sends the checked moves with their reasons', async () => {
    let sent: unknown
    server.use(
      http.put(`${TEST_API_BASE}/api/v1.0/projects/PAN/process/types/spike/transitions`, async ({ request }) => {
        sent = await request.json()
        return HttpResponse.json(type)
      }),
    )
    renderWithProviders(<TypeTransitionsEditor projectKey="PAN" type={type} />)

    expect(screen.getByText('With no transition checked, any move is allowed.')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('checkbox', { name: 'New → Done' }))
    await userEvent.type(screen.getByRole('combobox', { name: 'Reasons for New to Done' }), 'Answered{enter}')
    await userEvent.click(screen.getByRole('button', { name: 'Save' }))

    await waitFor(() => expect(sent).toEqual([{ fromStateId: 'new', toStateId: 'done', reasons: ['Answered'] }]))
  })
})
