import { useMemo, useState } from 'react'
import { useAccounts } from './useAccounts'
import { useCards } from './useCards'

/**
 * The currencies the user keeps money in, and the one the charts show (BRL first). One currency per chart:
 * there is no conversion yet, so the switch only matters when there is more than one.
 */
export function useChartCurrency() {
  const { data: accounts } = useAccounts()
  const { data: cards } = useCards()
  const currencies = useMemo(
    () => [...new Set([...(accounts ?? []).map((a) => a.currency), ...(cards ?? []).map((c) => c.currency)])].sort(),
    [accounts, cards],
  )
  const [picked, setPicked] = useState<string>()
  const currency = picked && currencies.includes(picked) ? picked : currencies.includes('BRL') ? 'BRL' : (currencies[0] ?? 'BRL')
  return { currency, currencies, setCurrency: setPicked }
}
