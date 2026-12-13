import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import Pager from './Pager'

afterEach(cleanup)

// Design audit, A21: a single pagination for the registers, the staging area and the audit log.
it('shows nothing when everything fits on one page', () => {
  const { container } = render(<Pager page={1} size={25} total={25} onPage={() => {}} />)
  expect(container.firstChild).toBeNull()
})

it('writes the range, names the navigation and bounds both buttons', () => {
  const onPage = vi.fn()
  const { rerender } = render(<Pager page={1} size={25} total={1241} onPage={onPage} label="Register pages" />)
  const nav = screen.getByRole('navigation', { name: 'Register pages' })
  expect(nav.textContent).toContain('1–25 of 1,241')
  expect(screen.getByRole('button', { name: '‹ Previous' }).disabled).toBe(true)
  fireEvent.click(screen.getByRole('button', { name: 'Next ›' }))
  expect(onPage).toHaveBeenCalledWith(2)
  rerender(<Pager page={50} size={25} total={1241} onPage={onPage} label="Register pages" />)
  expect(screen.getByRole('navigation').textContent).toContain('1,226–1,241 of 1,241')
  expect(screen.getByRole('button', { name: 'Next ›' }).disabled).toBe(true)
  fireEvent.click(screen.getByRole('button', { name: '‹ Previous' }))
  expect(onPage).toHaveBeenCalledWith(49)
})
