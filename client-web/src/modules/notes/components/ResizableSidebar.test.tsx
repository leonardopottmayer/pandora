import { beforeAll, beforeEach, expect, it } from 'vitest'
import { fireEvent, screen } from '@testing-library/react'
import i18n from '@/i18n'
import { renderWithProviders } from '@/test/utils'
import { ResizableSidebar } from './ResizableSidebar'

const KEY = 'pandora.notes_sidebar_width'
const edge = () => screen.getByRole('separator', { name: 'Resize the sidebar' })

beforeAll(async () => { await i18n.changeLanguage('en') })
beforeEach(() => localStorage.clear())

it('resizes by keyboard within the limits, remembers the width and resets on double click', () => {
  const { unmount } = renderWithProviders(<ResizableSidebar>tree</ResizableSidebar>)
  expect(edge()).toHaveAttribute('aria-valuenow', '272')
  fireEvent.keyDown(edge(), { key: 'ArrowRight' })
  expect(edge()).toHaveAttribute('aria-valuenow', '288')
  for (let i = 0; i < 20; i++) fireEvent.keyDown(edge(), { key: 'ArrowRight' })
  expect(edge()).toHaveAttribute('aria-valuenow', '480')
  unmount()

  renderWithProviders(<ResizableSidebar>tree</ResizableSidebar>)
  expect(edge()).toHaveAttribute('aria-valuenow', '480')
  fireEvent.doubleClick(edge())
  expect(edge()).toHaveAttribute('aria-valuenow', '272')
  expect(localStorage.getItem(KEY)).toBe('272')
})

it('ignores a stored width that is not usable', () => {
  localStorage.setItem(KEY, 'wide')
  renderWithProviders(<ResizableSidebar>tree</ResizableSidebar>)
  expect(edge()).toHaveAttribute('aria-valuenow', '272')
})
