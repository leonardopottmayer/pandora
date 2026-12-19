import { describe, expect, it } from 'vitest'
import { parseEventStream } from './eventStream'

describe('parseEventStream', () => {
  it('returns the data of complete messages and keeps the partial one', () => {
    const { payloads, rest } = parseEventStream('retry: 3000\r\n\r\nid: 1\r\nevent: a\r\ndata: {"x":1}\r\n\r\nid: 2\r\ndata: {"x"')

    expect(payloads).toEqual(['{"x":1}'])
    expect(rest).toBe('id: 2\ndata: {"x"')
  })

  it('joins a message split across chunks', () => {
    const first = parseEventStream('data: {"x":')
    const second = parseEventStream(first.rest + '2}\n\n')

    expect(first.payloads).toEqual([])
    expect(second.payloads).toEqual(['{"x":2}'])
  })
})
