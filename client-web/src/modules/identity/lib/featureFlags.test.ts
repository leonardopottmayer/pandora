import { afterEach, describe, expect, it } from 'vitest'
import { http, HttpResponse } from 'msw'
import { OpenFeature, ProviderEvents } from '@openfeature/web-sdk'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { currentFlags, isFlagOn, syncFeatureFlags } from './featureFlags'

const OFREP = `${TEST_API_BASE}/api/ofrep/v1/evaluate/flags`

function ready(): Promise<void> {
  return new Promise((resolve) => OpenFeature.addHandler(ProviderEvents.Ready, () => resolve()))
}

describe('feature flags', () => {
  afterEach(() => syncFeatureFlags(null))

  it('reads every flag as on until they load', () => {
    expect(isFlagOn('notes')).toBe(true)
  })

  it('evaluates the flags through the OFREP endpoint for the signed-in user', async () => {
    let body: unknown
    server.use(
      http.post(OFREP, async ({ request }) => {
        body = await request.json()
        return HttpResponse.json({ flags: [{ key: 'notes', value: false, reason: 'STATIC', variant: 'off' }] })
      }),
    )
    const before = currentFlags()

    const loaded = ready()
    syncFeatureFlags('u1')
    await loaded

    expect(isFlagOn('notes')).toBe(false)
    expect(isFlagOn('finances')).toBe(true)
    expect(currentFlags()).not.toBe(before)
    expect(body).toEqual({ context: { targetingKey: 'u1' } })
  })
})
