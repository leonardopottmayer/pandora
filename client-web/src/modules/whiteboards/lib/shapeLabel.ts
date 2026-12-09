/** A shape's name in the user's language: a basic shape's, or a library shape's (spec Q7). */
export const shapeLabel = (t: (key: string) => string, name: string) => {
  const [library, shape] = name.split('.')
  return t(library === 'basic' ? `whiteboards.shapes.${shape}` : `whiteboards.libraries.${library}.${shape}`)
}
