/** One page of a PDF: a JPEG filling it. */
export interface PdfPage {
  jpeg: Uint8Array
  /** The picture's size in pixels. */
  width: number
  height: number
  /** The page's size in points. */
  pageWidth: number
  pageHeight: number
}

/**
 * A PDF of pages that are each one JPEG (spec Q6 D3): the catalog, the page tree, and per page its page, its content
 * (draw the picture over the whole page) and the picture, with the cross-reference table at the end.
 */
export function writePdf(pages: PdfPage[]): Uint8Array {
  const chunks: Uint8Array[] = []
  const offsets: number[] = []
  let length = 0
  const put = (part: string | Uint8Array) => {
    const bytes = typeof part === 'string' ? new TextEncoder().encode(part) : part
    chunks.push(bytes)
    length += bytes.length
  }
  const object = (id: number, body: string, stream?: Uint8Array) => {
    offsets[id] = length
    put(`${id} 0 obj\n${body}\n`)
    if (stream) {
      put('stream\n')
      put(stream)
      put('\nendstream\n')
    }
    put('endobj\n')
  }

  put('%PDF-1.4\n%\u00e2\u00e3\n')
  const pageId = (i: number) => 3 + i * 3
  object(1, '<< /Type /Catalog /Pages 2 0 R >>')
  object(2, `<< /Type /Pages /Kids [${pages.map((_, i) => `${pageId(i)} 0 R`).join(' ')}] /Count ${pages.length} >>`)
  pages.forEach((page, i) => {
    const id = pageId(i)
    const w = +page.pageWidth.toFixed(2)
    const h = +page.pageHeight.toFixed(2)
    object(id, `<< /Type /Page /Parent 2 0 R /MediaBox [0 0 ${w} ${h}] /Resources << /XObject << /Im ${id + 2} 0 R >> >> /Contents ${id + 1} 0 R >>`)
    const content = new TextEncoder().encode(`q ${w} 0 0 ${h} 0 0 cm /Im Do Q`)
    object(id + 1, `<< /Length ${content.length} >>`, content)
    object(id + 2, `<< /Type /XObject /Subtype /Image /Width ${page.width} /Height ${page.height} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length ${page.jpeg.length} >>`, page.jpeg)
  })

  const xref = length
  const count = offsets.length
  put(`xref\n0 ${count}\n0000000000 65535 f \n`)
  for (let id = 1; id < count; id++) put(`${String(offsets[id]).padStart(10, '0')} 00000 n \n`)
  put(`trailer\n<< /Size ${count} /Root 1 0 R >>\nstartxref\n${xref}\n%%EOF\n`)

  const out = new Uint8Array(length)
  let at = 0
  for (const chunk of chunks) {
    out.set(chunk, at)
    at += chunk.length
  }
  return out
}
