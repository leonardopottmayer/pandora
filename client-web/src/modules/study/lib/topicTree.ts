import type { TopicDto } from '../models'

export type TopicRow = TopicDto & { children?: TopicRow[] }

/** The topics as a tree, in list order; a topic whose parent is not in the list sits at the top. */
export function topicTree(topics: TopicDto[]): TopicRow[] {
  const rows = new Map(topics.map((topic) => [topic.id, { ...topic } as TopicRow]))
  const roots: TopicRow[] = []
  for (const row of rows.values()) {
    const parent = row.parentId ? rows.get(row.parentId) : undefined
    if (parent) (parent.children ??= []).push(row)
    else roots.push(row)
  }
  return roots
}

/** The topic and every topic below it: what a topic cannot be moved under. */
export function withDescendants(topics: TopicDto[], id: string): Set<string> {
  const ids = new Set([id])
  for (let grew = true; grew; ) {
    grew = false
    for (const topic of topics)
      if (topic.parentId && ids.has(topic.parentId) && !ids.has(topic.id)) { ids.add(topic.id); grew = true }
  }
  return ids
}
