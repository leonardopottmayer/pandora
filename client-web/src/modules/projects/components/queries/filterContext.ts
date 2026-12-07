import { useTranslation } from 'react-i18next'
import type { TFunction } from 'i18next'
import {
  LINK_RELATION_KINDS,
  STATE_CATEGORIES,
  type AreaDto,
  type CustomFieldDto,
  type IterationDto,
  type MemberDto,
  type ProjectDetailDto,
  type ReleaseDto,
} from '../../models'
import { useAreas, useIterations, useMembers, useReleases } from '../../hooks/usePlanning'
import { flattenColumns } from '../../lib/boards'
import { SYSTEM_FIELDS } from '../../lib/queries'

type Option = { value: string; label: string }

/** What the builder offers: the field picker's groups and, per field, the values to pick from. */
export interface FilterContext {
  fields: CustomFieldDto[]
  fieldGroups: { label: string; options: Option[] }[]
  valuesOf: (field: string) => Option[]
}

/** The builder's options from the project's process, iterations, areas, releases and members. */
export function filterContext(
  detail: ProjectDetailDto,
  data: { iterations: IterationDto[]; areas: AreaDto[]; releases: ReleaseDto[]; members: MemberDto[] },
  t: TFunction,
): FilterContext {
  const named = (names: string[]) => [...new Set(names)].map((n) => ({ value: n, label: n }))
  const paths = (tree: (IterationDto | AreaDto)[]) => named(flattenColumns(tree).map((f) => f.column.path))
  const users = [
    { value: '@me', label: t('projects.queries.macros.me') },
    ...data.members.filter((m) => !m.isMe).map((m) => ({ value: m.userId, label: m.userId })),
  ]
  const system: Record<string, Option[]> = {
    type: named(detail.types.map((x) => x.name)),
    state: named(detail.types.flatMap((x) => x.states.map((s) => s.name))),
    category: STATE_CATEGORIES.map((c) => ({ value: c, label: t(`projects.categories.${c}`) })),
    release: named(data.releases.map((r) => r.name)),
    iteration: [{ value: '@current-sprint', label: t('projects.queries.macros.currentSprint') }, ...paths(data.iterations)],
    area: paths(data.areas),
    assignee: users,
    hasChildren: [
      { value: 'true', label: t('common.yes') },
      { value: 'false', label: t('common.no') },
    ],
  }
  const label = (f: string) => t(`projects.fields.${f}`, { defaultValue: f })
  return {
    fields: detail.fields,
    fieldGroups: [
      {
        label: t('projects.queries.systemFields'),
        options: SYSTEM_FIELDS.filter(([, kind]) => kind !== 'relation').map(([f]) => ({ value: f, label: label(f) })),
      },
      {
        label: t('projects.queries.relations'),
        options: [
          { value: 'children', label: label('children') },
          ...LINK_RELATION_KINDS.map((k) => ({ value: `linked:${k}`, label: t(`projects.links.relations.${k}`) })),
        ],
      },
      ...(detail.fields.length
        ? [{ label: t('projects.queries.customFields'), options: detail.fields.map((f) => ({ value: `custom:${f.id}`, label: f.name })) }]
        : []),
    ],
    valuesOf: (field) => {
      if (system[field]) return system[field]
      const custom = detail.fields.find((f) => `custom:${f.id}` === field)
      if (custom?.type === 'user') return users
      if (custom?.type === 'boolean') return system.hasChildren
      return (custom?.config.options ?? []).map((o) => ({ value: o.id, label: o.label }))
    },
  }
}

/** `filterContext` over the project's data, loaded here. */
export function useFilterContext(detail: ProjectDetailDto): FilterContext {
  const { t } = useTranslation()
  const key = detail.project.key
  const { data: iterations = [] } = useIterations(key)
  const { data: areas = [] } = useAreas(key)
  const { data: releases = [] } = useReleases(key)
  const { data: members = [] } = useMembers(key)
  return filterContext(detail, { iterations, areas, releases, members }, t)
}
