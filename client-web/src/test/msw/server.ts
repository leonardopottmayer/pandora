import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { TEST_API_BASE } from '../constants'

// Each test registers its handlers with `server.use(...)`. The one default: the feature flags a
// signed-in AuthProvider asks for (none declared, so every flag reads as on).
export const server = setupServer(
  http.post(`${TEST_API_BASE}/api/ofrep/v1/evaluate/flags`, () => HttpResponse.json({ flags: [] })),
)
