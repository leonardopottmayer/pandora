import { describe, expect, it } from 'vitest'
import { runsFromHtml } from './highlight'

describe('runsFromHtml', () => {
  it('reads highlight.js HTML back as colored runs per line', () => {
    const html = '<span class="hljs-keyword">const</span> a = <span class="hljs-string">&quot;x\ny&quot;</span>'
    expect(runsFromHtml(html)).toEqual([
      [{ text: 'const', scope: 'keyword' }, { text: ' a = ', scope: '' }, { text: '"x', scope: 'string' }],
      [{ text: 'y"', scope: 'string' }],
    ])
  })
})
