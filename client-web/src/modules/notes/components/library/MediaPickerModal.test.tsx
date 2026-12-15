import { beforeAll, describe, expect, it, vi } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import type { MediaItemDto } from '../../models'
import { MediaPickerModal } from './MediaPickerModal'

const ok = (data: unknown) => HttpResponse.json({ success: true, data })

const beach = {
  id: 'm1',
  folderId: null,
  name: 'beach.png',
  extension: 'png',
  contentType: 'image/png',
  category: 'image',
  sizeBytes: '100',
  width: 10,
  height: 10,
  hasThumbnail: false,
  tagIds: [],
  usageCount: 0,
  createdAt: '2026-11-02T10:00:00Z',
  updatedAt: null,
}

const picked: MediaItemDto = {
  id: 'm1',
  kind: 'image',
  name: 'beach.png',
  contentType: 'image/png',
  sizeBytes: 100,
  width: 10,
  height: 10,
  url: '/api/v1/notes/media/m1',
  thumbnailUrl: '/api/v1/notes/media/m1/thumbnail',
}

beforeAll(async () => {
  await i18n.changeLanguage('en')
  URL.createObjectURL = vi.fn(() => 'blob:fake')
})

describe('MediaPickerModal', () => {
  it('lists the library images when picking an image, and hands back the one clicked as a note embeds it', async () => {
    const listed: string[] = []
    server.use(
      http.get(`${TEST_API_BASE}/api/v1/files/library/folders`, () => ok({ folders: [], rootFileCount: 0, totalFileCount: 1 })),
      http.get(`${TEST_API_BASE}/api/v1/files/library`, ({ request }) => {
        listed.push(new URL(request.url).searchParams.get('category') ?? '')
        return ok({ items: [beach], hasMore: false })
      }),
    )
    const onPick = vi.fn()
    const user = userEvent.setup()
    renderWithProviders(<MediaPickerModal open kind="image" onPick={onPick} onClose={() => {}} />)

    await user.click(await screen.findByRole('button', { name: 'beach.png' }))

    expect(listed[0]).toBe('image')
    expect(onPick).toHaveBeenCalledWith(picked)
  })
})
