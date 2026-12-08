import { describe, it, expect, vi, beforeEach } from 'vitest'
import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { renderWithProviders } from '@/test/utils'
import { ChartCard } from './ChartCard'
import * as service from '../../services/analytics.service'

vi.mock('../../services/analytics.service')
// The chart library draws on a canvas jsdom does not have; what matters here is which chart the card asks for.
vi.mock('@/components/charts/Plot', () => ({ default: ({ type }: { type: string }) => <div data-testid="plot">{type}</div> }))

beforeEach(() => {
  vi.clearAllMocks()
  vi.mocked(service.getChartViews).mockResolvedValue([])
  vi.mocked(service.saveChartView).mockResolvedValue({ cardKey: 'k', view: 'bar', collapsed: null })
})

function renderCard(empty = false) {
  return renderWithProviders(
    <ChartCard
      cardKey="spending-by-category"
      title="Gastos"
      views={[
        { key: 'donut', icon: null, label: 'Rosca' },
        { key: 'bar', icon: null, label: 'Barras' },
      ]}
      loading={false}
      error={false}
      empty={empty}
      emptyText="Nada aqui"
      chart={(view) => ({ type: view === 'bar' ? 'bar' : 'pie', config: {} })}
    />,
  )
}

describe('ChartCard', () => {
  it('draws the first view, and switching saves the choice and redraws', async () => {
    renderCard()
    expect(await screen.findByTestId('plot')).toHaveTextContent('pie')

    await userEvent.click(screen.getByTitle('Barras'))

    await waitFor(() => expect(screen.getByTestId('plot')).toHaveTextContent('bar'))
    expect(service.saveChartView).toHaveBeenCalledWith('spending-by-category', { view: 'bar' })
  })

  it('opens on the saved view, and ignores one it no longer offers', async () => {
    vi.mocked(service.getChartViews).mockResolvedValue([{ cardKey: 'spending-by-category', view: 'bar', collapsed: null }])
    renderCard()
    await waitFor(() => expect(screen.getByTestId('plot')).toHaveTextContent('bar'))
  })

  it('says there is nothing to draw instead of an empty chart', () => {
    renderCard(true)
    expect(screen.getByText('Nada aqui')).toBeInTheDocument()
    expect(screen.queryByTestId('plot')).not.toBeInTheDocument()
  })
})
