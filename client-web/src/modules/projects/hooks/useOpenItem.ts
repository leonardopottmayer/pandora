import { useNavigate, useParams } from 'react-router-dom'

/** Opens an item on its own page, inside the current project. */
export function useOpenItem() {
  const { key = '' } = useParams()
  const navigate = useNavigate()
  return (itemKey: string) => navigate(`/projects/${key}/items/${itemKey}`)
}
