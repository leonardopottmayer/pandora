import { beforeAll, describe, expect, it } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import { SourceFormModal } from './SourceFormModal'

const BASE = `${TEST_API_BASE}/api/v1.0/radar`
const ok = (data: unknown) => HttpResponse.json({ success: true, data })

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('SourceFormModal', () => {
  it('guesses the plugin from a pasted address, shows what it found and follows it', async () => {
    let followed: Record<string, unknown> | null = null
    server.use(
      http.get(`${BASE}/plugins`, () =>
        ok([{ key: 'youtube', output: 'item', canFollow: true, canSearch: false, fields: [{ key: 'channel', labelKey: 'radar.fields.channel', type: 'text', required: true, options: null, default: null }] }]),
      ),
      http.post(`${BASE}/sources/resolve`, async ({ request }) => {
        const body = (await request.json()) as { plugin: string | null; values: Record<string, string> }
        expect(body).toEqual({ plugin: null, values: { input: '@ManoDeyvin' } })
        return ok({ plugin: 'youtube', config: { channelId: 'UC1' }, name: 'Mano Deyvin', iconUrl: null })
      }),
      http.post(`${BASE}/sources`, async ({ request }) => {
        followed = (await request.json()) as Record<string, unknown>
        return ok({ id: 's1' })
      }),
    )
    renderWithProviders(<SourceFormModal open radarId="r1" source={null} onClose={() => {}} />)

    const dialog = await screen.findByRole('dialog')
    expect(within(dialog).getByRole('button', { name: 'Follow' })).toBeDisabled()
    await userEvent.type(within(dialog).getByLabelText('Address'), '@ManoDeyvin')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Find' }))
    expect(await within(dialog).findByText('Mano Deyvin')).toBeInTheDocument()

    await userEvent.click(within(dialog).getByRole('switch', { name: 'Skip Shorts' }))
    await userEvent.click(within(dialog).getByRole('button', { name: 'Follow' }))

    await waitFor(() => expect(followed).not.toBeNull())
    expect(followed).toMatchObject({ radarId: 'r1', plugin: 'youtube', values: { input: '@ManoDeyvin' }, delivery: 'digest', filters: { noShorts: true } })
  })
})
