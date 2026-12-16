import { apiClient } from '@/lib/api/client'

const BASE = '/api/v1.0/finances/preferences'

export interface FinancesPreferences {
  /** Receipts that reach the queue are read by the AI into a pending expense. Off by default. */
  readReceiptsWithAi: boolean
}

/** The defaults when never saved. */
export async function getPreferences(): Promise<FinancesPreferences> {
  const { data } = await apiClient.get<FinancesPreferences>(BASE)
  return data
}

export async function savePreferences(body: FinancesPreferences): Promise<FinancesPreferences> {
  const { data } = await apiClient.put<FinancesPreferences>(BASE, body)
  return data
}
