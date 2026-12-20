import { beforeAll, describe, expect, it } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import type { FeedItemDto } from '../models'
import { FeedCard } from './FeedCard'

const item: FeedItemDto = {
  id: 'ri1', radarId: 'r1', itemId: 'i1', sourceId: 's1', sourceName: '.NET Blog', sourceIconUrl: null, plugin: 'rss',
  url: 'https://devblogs.microsoft.com/dotnet/announcing-dotnet-11/', title: 'Announcing .NET 11', author: null,
  publishedAt: '2026-12-20T10:00:00Z', excerpt: 'The excerpt', thumbnailUrl: null,
  extra: { durationSeconds: null, isShort: false, isLive: false, points: null, comments: null, memberOnly: false, language: null },
  status: 'scored', filterReason: null, relevance: 92, quality: 85, summary: 'What is new in .NET 11.', reason: 'Core topic',
  qualityReason: 'Dense', tags: ['dotnet'], mustHave: false, discovery: false, feedback: null, saved: false, readAt: null,
  createdAt: '2026-12-20T10:01:00Z',
  topicId: null,
  storyId: null,
}

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('FeedCard', () => {
  it('shows the AI summary and scores, and sends a 👍', async () => {
    let sent: unknown = null
    server.use(
      http.patch(`${TEST_API_BASE}/api/v1.0/radar/items/ri1`, async ({ request }) => {
        sent = await request.json()
        return HttpResponse.json({ success: true, data: { ...item, feedback: 'up' } })
      }),
    )
    renderWithProviders(<FeedCard item={item} />)

    expect(screen.getByText('What is new in .NET 11.')).toBeInTheDocument()
    expect(screen.queryByText('The excerpt')).not.toBeInTheDocument()
    expect(screen.getByText('Relevance 92')).toBeInTheDocument()
    expect(screen.getByText('Quality 85')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'More like this' }))
    await waitFor(() => expect(sent).toEqual({ feedback: 'up' }))
  })
})
