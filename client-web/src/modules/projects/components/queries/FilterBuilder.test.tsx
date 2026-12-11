import { useState } from 'react'
import { beforeAll, describe, expect, it } from 'vitest'
import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { renderWithProviders } from '@/test/utils'
import type { ProjectDetailDto, QueryNode } from '../../models'
import type { GroupNode } from '../../lib/queries'
import { FilterBuilder } from './FilterBuilder'
import { filterContext } from './filterContext'

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

const detail = {
  project: { key: 'PAN', role: 'admin' },
  levels: [],
  fields: [{ id: 'sev', name: 'Severity', type: 'single-select', config: { options: [{ id: 'o1', label: 'Critical' }] }, position: 0 }],
  types: [
    { id: 'bug', name: 'Bug', states: [{ id: 's1', name: 'Active' }] },
    { id: 'story', name: 'Story', states: [{ id: 's2', name: 'Active' }, { id: 's3', name: 'Done' }] },
  ],
} as unknown as ProjectDetailDto

const lastDropdown = () => within([...document.querySelectorAll<HTMLElement>('.ant-select-dropdown')].at(-1)!)

function setup(initial: GroupNode) {
  const seen: QueryNode[] = []
  function Harness() {
    const [value, setValue] = useState(initial)
    return (
      <FilterBuilder
        value={value}
        ctx={filterContext(detail, { iterations: [], areas: [], releases: [], members: [] }, i18n.t)}
        onChange={(g) => {
          seen.push(g)
          setValue(g)
        }}
      />
    )
  }
  renderWithProviders(<Harness />)
  return () => seen.at(-1)
}

describe('FilterBuilder', () => {
  it('adds a condition and resets its operator and value when the field changes', async () => {
    const last = setup({ and: [] })
    expect(screen.getByText('No conditions: every item matches.')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: /Condition/ }))
    expect(last()).toEqual({ and: [{ field: 'title', op: 'contains', value: '' }] })

    await userEvent.click(screen.getByRole('combobox', { name: 'Field' }))
    await userEvent.click(lastDropdown().getByTitle('Priority'))
    expect(last()).toEqual({ and: [{ field: 'priority', op: 'eq', value: null }] })
    expect(screen.getByRole('spinbutton', { name: 'Value' })).toBeInTheDocument()
  })

  it('offers the project’s values for a choice field and wraps a condition in not', async () => {
    const last = setup({ and: [{ field: 'state', op: 'eq', value: '' }] })

    await userEvent.click(screen.getByRole('combobox', { name: 'Value' }))
    // Each state name once, across types.
    expect(lastDropdown().getAllByTitle('Active')).toHaveLength(1)
    await userEvent.click(lastDropdown().getByTitle('Done'))
    expect(last()).toEqual({ and: [{ field: 'state', op: 'eq', value: 'Done' }] })

    await userEvent.click(screen.getByRole('checkbox', { name: 'Not' }))
    expect(last()).toEqual({ and: [{ not: { field: 'state', op: 'eq', value: 'Done' } }] })
  })

  it('edits a relation’s nested filter and removes a node', async () => {
    const last = setup({ and: [{ field: 'children', op: 'match', value: { and: [] } }] })

    // The nested group has its own "Condition" button.
    const add = screen.getAllByRole('button', { name: /Condition/ })
    expect(add).toHaveLength(2)
    await userEvent.click(add[1])
    expect(last()).toEqual({ and: [{ field: 'children', op: 'match', value: { and: [{ field: 'title', op: 'contains', value: '' }] } }] })

    await userEvent.click(screen.getAllByRole('button', { name: 'Remove' })[0])
    expect(last()).toEqual({ and: [] })
  })
})
