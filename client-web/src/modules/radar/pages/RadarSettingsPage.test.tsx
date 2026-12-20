import { beforeAll, describe, expect, it } from 'vitest'
import { http, HttpResponse } from 'msw'
import { Route, Routes } from 'react-router-dom'
import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import { RadarSettingsPage } from './RadarSettingsPage'

const radar = {
  id: 'r1', name: 'Tech', icon: null, color: null, position: 0, interestProfile: null, mustHave: [], blocked: [], minRelevance: 60,
  minQuality: 60, groupStories: false, briefing: false, digestFrequency: 'daily', digestTime: '08:00:00', digestWeekday: 1,
  digestMaxItems: 10, discoveryShare: 0,
}

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('RadarSettingsPage', () => {
  it('previews the digest that would go out now', async () => {
    server.use(
      http.get(`${TEST_API_BASE}/api/v1.0/radar/radars`, () => HttpResponse.json({ success: true, data: [radar] })),
      http.post(`${TEST_API_BASE}/api/v1.0/radar/radars/r1/digest/preview`, () =>
        HttpResponse.json({ success: true, data: [{ id: 'ri1', title: 'Announcing .NET 11', sourceName: '.NET Blog', url: 'https://example.com/a' }] }),
      ),
    )
    renderWithProviders(
      <Routes>
        <Route path="/radar/:radarId/settings" element={<RadarSettingsPage />} />
      </Routes>,
      { route: '/radar/r1/settings' },
    )

    await userEvent.click(await screen.findByRole('button', { name: 'Preview digest' }))
    expect(await screen.findByText(/Announcing \.NET 11/)).toBeInTheDocument()
    expect(screen.getByText('.NET Blog')).toBeInTheDocument()
  })
})
