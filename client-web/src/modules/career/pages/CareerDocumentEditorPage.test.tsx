import { beforeAll, describe, expect, it } from 'vitest'
import { http, HttpResponse } from 'msw'
import { Route, Routes } from 'react-router-dom'
import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import { CareerDocumentEditorPage } from './CareerDocumentEditorPage'

const BASE = `${TEST_API_BASE}/api/v1.0/career`
const ok = (data: unknown) => HttpResponse.json({ success: true, data })

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('CareerDocumentEditorPage', () => {
  it('assembles a new resume, checks it against the chosen profile and saves the edited content', async () => {
    let checked: { rules: { name: string } } | null = null
    let saved: Record<string, unknown> | null = null
    server.use(
      http.get(`${BASE}/documents`, () => ok([])),
      http.get(`${BASE}/rule-profiles`, () => ok([{
        id: 'r1', name: 'Backend EN', language: 'en', maxPages: 2, minAchievementsPerPosition: 1, maxAchievementsPerPosition: 3,
        achievementFormat: 'any', requireMetric: true, highlightTechnologyIds: [], instructions: null,
      }])),
      http.get(`${BASE}/profile`, () => ok({ fullName: 'Ana Lima', headline: 'Backend', email: 'ana@example.com', phone: null, location: null, links: [], updatedAt: null })),
      http.get(`${BASE}/positions`, () => ok([{ id: 'p1', companyId: 'c1', title: 'Engineer', employmentType: 'clt', workMode: null, startDate: '2022-01-01', endDate: null, summary: null, notesPageId: null, technologyIds: [] }])),
      http.get(`${BASE}/companies`, () => ok([{ id: 'c1', name: 'Acme', website: null, location: null, notesPageId: null }])),
      http.get(`${BASE}/achievements`, () => ok([{ id: 'a1', positionId: 'p1', projectId: null, title: 'Queue', format: 'xyz', situation: null, task: null, action: null, result: null, metric: null, text: 'Moved billing to a queue', language: 'en', technologyIds: [], logEntryIds: [], createdAt: '2026-01-01T00:00:00Z' }])),
      http.get(`${BASE}/technologies`, () => ok([])),
      http.get(`${BASE}/credentials`, () => ok([])),
      http.post(`${BASE}/documents/check`, async ({ request }) => {
        checked = (await request.json()) as typeof checked
        return ok([{ rule: 'require-metric', subject: 'Moved billing to a queue', count: null }])
      }),
      http.post(`${BASE}/documents`, async ({ request }) => {
        saved = (await request.json()) as Record<string, unknown>
        return ok({ id: 'd1', ...saved, rules: null, origin: 'manual', copiedFromId: null, createdAt: '2026-12-19T00:00:00Z', updatedAt: null })
      }),
    )
    renderWithProviders(
      <Routes><Route path="/carreira/documentos/:id" element={<CareerDocumentEditorPage />} /></Routes>,
      { route: '/carreira/documentos/novo' },
    )

    expect(await screen.findByLabelText('Full name')).toHaveValue('Ana Lima')
    const bullet = screen.getByLabelText('Bullet')
    expect(bullet).toHaveValue('Moved billing to a queue')
    expect(checked).toBeNull()

    await userEvent.click(screen.getByLabelText('Rule profile'))
    await userEvent.click(await screen.findByTitle('Backend EN'))
    expect(await screen.findByText('No number: "Moved billing to a queue".', {}, { timeout: 3000 })).toBeInTheDocument()
    expect(checked!.rules.name).toBe('Backend EN')

    await userEvent.clear(bullet)
    await userEvent.type(bullet, 'Cut billing time by 40%')
    await userEvent.click(screen.getByRole('button', { name: /Save/ }))
    await waitFor(() => expect(saved).not.toBeNull())
    expect(saved).toMatchObject({ kind: 'resume', title: 'Resume', templateKey: 'classic', language: 'en', ruleProfileId: 'r1' })
    const experience = (saved!.content as { sections: { items?: { bullets: { achievementId: string; text: string }[] }[] }[] }).sections[0]
    expect(experience.items![0].bullets).toEqual([{ achievementId: 'a1', text: 'Cut billing time by 40%' }])
  })

  it('generates with AI, refines with one undo and saves as written by AI', async () => {
    let generated: Record<string, unknown> | null = null
    let saved: Record<string, unknown> | null = null
    const content = (summary: string) => ({ header: { fullName: 'Ana Lima' }, summary, sections: [] })
    server.use(
      http.get(`${BASE}/documents`, () => ok([])),
      http.get(`${BASE}/rule-profiles`, () => ok([])),
      http.get(`${BASE}/profile`, () => ok({ fullName: 'Ana Lima', headline: null, email: null, phone: null, location: null, links: [], updatedAt: null })),
      ...['positions', 'companies', 'achievements', 'technologies', 'credentials'].map((r) => http.get(`${BASE}/${r}`, () => ok([]))),
      http.post(`${BASE}/documents/generate`, async ({ request }) => {
        generated = (await request.json()) as Record<string, unknown>
        return ok({ content: content('Written by AI'), warnings: [] })
      }),
      http.post(`${BASE}/documents/refine`, () => ok({ content: content('Shorter'), warnings: [] })),
      http.post(`${BASE}/documents`, async ({ request }) => {
        saved = (await request.json()) as Record<string, unknown>
        return ok({ id: 'd2', ...saved, rules: null, copiedFromId: null, createdAt: '2026-12-19T00:00:00Z', updatedAt: null })
      }),
    )
    renderWithProviders(
      <Routes><Route path="/carreira/documentos/:id" element={<CareerDocumentEditorPage />} /></Routes>,
      { route: '/carreira/documentos/novo' },
    )

    await userEvent.click(await screen.findByRole('button', { name: /Generate with AI/ }))
    await userEvent.type(await screen.findByLabelText('Extra instructions for this resume (optional)'), 'One page')
    await userEvent.click(screen.getByLabelText('Include the linked Notes pages'))
    await userEvent.click(screen.getByRole('button', { name: 'Generate' }))
    const summary = screen.getByLabelText('Summary', { selector: 'textarea' })
    await waitFor(() => expect(summary).toHaveValue('Written by AI'))
    expect(generated).toMatchObject({ language: 'en', instructions: 'One page', includeNotesPages: true, ruleProfileId: null })

    await userEvent.type(screen.getByLabelText('Refine'), 'shorter{Enter}')
    await waitFor(() => expect(summary).toHaveValue('Shorter'))
    await userEvent.click(screen.getByRole('button', { name: /Undo/ }))
    expect(summary).toHaveValue('Written by AI')
    expect(screen.queryByRole('button', { name: /Undo/ })).toBeNull()

    await userEvent.click(screen.getByRole('button', { name: /Save/ }))
    await waitFor(() => expect(saved).not.toBeNull())
    expect(saved).toMatchObject({ origin: 'ai', content: { summary: 'Written by AI' } })
  })

  it('writes LinkedIn texts with their limits and saves them without a template', async () => {
    let saved: Record<string, unknown> | null = null
    server.use(
      http.get(`${BASE}/documents`, () => ok([])),
      http.get(`${BASE}/rule-profiles`, () => ok([])),
      http.get(`${BASE}/profile`, () => ok({ fullName: 'Ana Lima', headline: 'Backend engineer', email: null, phone: null, location: null, links: [], updatedAt: null })),
      http.get(`${BASE}/positions`, () => ok([{ id: 'p1', companyId: 'c1', title: 'Engineer', employmentType: 'clt', workMode: null, startDate: '2022-01-01', endDate: null, summary: null, notesPageId: null, technologyIds: [] }])),
      http.get(`${BASE}/companies`, () => ok([{ id: 'c1', name: 'Acme', website: null, location: null, notesPageId: null }])),
      http.get(`${BASE}/achievements`, () => ok([{ id: 'a1', positionId: 'p1', projectId: null, title: 'Queue', format: 'free', text: 'Cut 40% of the latency', language: 'en', createdAt: '2026-01-01T00:00:00Z' }])),
      ...['technologies', 'credentials', 'projects'].map((r) => http.get(`${BASE}/${r}`, () => ok([]))),
      http.post(`${BASE}/documents`, async ({ request }) => {
        saved = (await request.json()) as Record<string, unknown>
        return ok({ id: 'd3', ...saved, rules: null, copiedFromId: null, createdAt: '2026-12-19T00:00:00Z', updatedAt: null })
      }),
    )
    renderWithProviders(
      <Routes><Route path="/carreira/documentos/:id" element={<CareerDocumentEditorPage />} /></Routes>,
      { route: '/carreira/documentos/novo?tipo=linkedin' },
    )

    const headline = await screen.findByLabelText('Headline')
    expect(headline).toHaveValue('Backend engineer')
    expect(screen.getByLabelText('Engineer · Acme')).toHaveValue('• Cut 40% of the latency')
    expect(screen.queryByRole('button', { name: /Export PDF/ })).toBeNull()
    await userEvent.type(headline, 'x'.repeat(210))
    expect(screen.getByText('Over the platform limit of 220 characters.')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: /Save/ }))
    await waitFor(() => expect(saved).not.toBeNull())
    expect(saved).toMatchObject({ kind: 'linkedin', templateKey: null, title: 'LinkedIn' })
    expect((saved!.content as { sections: { kind: string; items?: { bullets: { achievementId: string }[] }[] }[] }).sections[2].items![0].bullets[0].achievementId).toBe('a1')
  })

  it('starts a GitHub profile with the README rendered and one description per repository', async () => {
    server.use(
      http.get(`${BASE}/documents`, () => ok([])),
      http.get(`${BASE}/rule-profiles`, () => ok([])),
      http.get(`${BASE}/profile`, () => ok({ fullName: 'Ana Lima', headline: 'Backend engineer', email: null, phone: null, location: null, links: [], updatedAt: null })),
      http.get(`${BASE}/projects`, () => ok([{ id: 'pr1', positionId: null, name: 'Pandora', context: null, role: null, summary: 'Personal system', impact: null, startDate: null, endDate: null, url: null, repositoryUrl: 'https://github.com/ana/pandora', notesPageId: null, technologyIds: [] }])),
      ...['positions', 'companies', 'achievements', 'technologies', 'credentials'].map((r) => http.get(`${BASE}/${r}`, () => ok([]))),
    )
    renderWithProviders(
      <Routes><Route path="/carreira/documentos/:id" element={<CareerDocumentEditorPage />} /></Routes>,
      { route: '/carreira/documentos/novo?tipo=github' },
    )

    expect(await screen.findByRole('heading', { name: 'Ana Lima' })).toBeInTheDocument()
    expect(screen.getByLabelText('pandora')).toHaveValue('Personal system')
    expect(screen.getByText('15/350')).toBeInTheDocument()
  })
})
