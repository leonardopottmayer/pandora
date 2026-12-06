import { describe, it, expect, beforeAll } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import dayjs from 'dayjs'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { AGENDA_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import type { CalendarDto, EventOccurrenceDto } from '../../models'
import { CalendarPage } from './CalendarPage'

const calendar: CalendarDto = {
  id: 'c1',
  name: 'Work',
  color: '#1677ff',
  isDefault: true,
  isVisible: true,
  timeZone: 'UTC',
  origin: 'Local',
  isReadOnly: false,
  archivedAt: null,
}

// An occurrence on today so it lands in the current month grid.
const today = dayjs().hour(10).minute(0).second(0)
const occurrence: EventOccurrenceDto = {
  eventId: 'e1',
  calendarId: 'c1',
  originalStartsAt: today.toISOString(),
  startsAt: today.toISOString(),
  endsAt: today.add(1, 'hour').toISOString(),
  isAllDay: false,
  title: 'Standup',
  description: null,
  location: null,
  url: null,
  status: 'Confirmed',
}

const series = {
  id: 'e1',
  calendarId: 'c1',
  title: 'Standup',
  description: null,
  location: null,
  url: null,
  startsAt: occurrence.startsAt,
  endsAt: occurrence.endsAt,
  isAllDay: false,
  timeZone: 'UTC',
  rrule: null,
  recurrenceEndsAt: null,
  status: 'Confirmed',
}

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

function mockBase(occurrences: EventOccurrenceDto[]) {
  server.use(
    http.get(`${AGENDA_BASE}/calendars`, () =>
      HttpResponse.json({ success: true, data: [calendar] }),
    ),
    http.get(`${AGENDA_BASE}/events`, () =>
      HttpResponse.json({ success: true, data: occurrences }),
    ),
  )
}

describe('CalendarPage', () => {
  it('renders occurrence pills for visible calendars', async () => {
    mockBase([occurrence])
    renderWithProviders(<CalendarPage />)
    expect(await screen.findByText('Standup')).toBeInTheDocument()
  })

  it('renders the timed event in the week view', async () => {
    // A fixed day: "today" differs between the test process (UTC in CI) and the user's time zone
    // for a few hours every night, which would put the event outside the week on screen.
    mockBase([{ ...occurrence, startsAt: '2026-11-10T13:00:00Z', endsAt: '2026-11-10T14:00:00Z' }])
    const user = userEvent.setup()
    renderWithProviders(<CalendarPage />, { route: '/?date=2026-11-10' })

    await screen.findByText('Standup')
    await user.click(screen.getByText('Week'))

    // The hour gutter and the titled event block are specific to the time-grid week view.
    expect(await screen.findByText('15:00')).toBeInTheDocument()
    expect(screen.getByTitle('Standup')).toBeInTheDocument()
  })

  it('opens the occurrence detail when a pill is clicked', async () => {
    mockBase([occurrence])
    server.use(
      http.get(`${AGENDA_BASE}/events/e1`, () => HttpResponse.json({ success: true, data: series })),
      http.get(`${AGENDA_BASE}/event/e1/alerts`, () =>
        HttpResponse.json({ success: true, data: [] }),
      ),
    )
    const user = userEvent.setup()
    renderWithProviders(<CalendarPage />)

    await user.click(await screen.findByText('Standup'))
    const dialog = await screen.findByRole('dialog')
    expect(within(dialog).getByRole('heading', { name: 'Standup' })).toBeInTheDocument()
    expect(within(dialog).getByText('Work')).toBeInTheDocument()
  })

  it('shows an event on every day it spans', async () => {
    mockBase([
      {
        ...occurrence,
        title: 'Retreat',
        startsAt: '2026-11-10T12:00:00Z',
        endsAt: '2026-11-11T12:00:00Z',
        originalStartsAt: '2026-11-10T12:00:00Z',
      },
    ])
    renderWithProviders(<CalendarPage />, { route: '/?date=2026-11-10' })

    await waitFor(() => expect(screen.getAllByText('Retreat')).toHaveLength(2))
  })

  it('opens the day view from a day number, kept in the URL', async () => {
    mockBase([])
    const user = userEvent.setup()
    renderWithProviders(<CalendarPage />, { route: '/?date=2026-11-10' })

    expect(await screen.findByRole('heading', { name: 'November 2026' })).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: '12' }))

    expect(await screen.findByRole('heading', { name: 'Thursday, November 12, 2026' })).toBeInTheDocument()
    expect(screen.getByText('15:00')).toBeInTheDocument()
  })

  it('asks which occurrences to delete only for a repeating event', async () => {
    mockBase([occurrence])
    const deleted: string[] = []
    server.use(
      http.get(`${AGENDA_BASE}/events/e1`, () =>
        HttpResponse.json({ success: true, data: { ...series, rrule: 'FREQ=DAILY' } }),
      ),
      http.get(`${AGENDA_BASE}/event/e1/alerts`, () => HttpResponse.json({ success: true, data: [] })),
      http.delete(`${AGENDA_BASE}/events/e1`, ({ request }) => {
        deleted.push(new URL(request.url).searchParams.get('scope') ?? '')
        return HttpResponse.json({ success: true, data: null })
      }),
    )
    const user = userEvent.setup()
    renderWithProviders(<CalendarPage />)

    await user.click(await screen.findByText('Standup'))
    const dialog = await screen.findByRole('dialog')
    await within(dialog).findByLabelText('Repeats')
    await user.click(within(dialog).getByRole('button', { name: 'Delete' }))
    await user.click(within(dialog).getByRole('button', { name: 'This event' }))

    await waitFor(() => expect(deleted).toEqual(['this']))
  })
})
