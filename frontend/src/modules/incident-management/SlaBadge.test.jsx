import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'

vi.mock('../../api', () => ({ api: {} }))
import { SlaBadge } from './config'

afterEach(cleanup)

describe('SLA state (INC-24)', () => {
  it('marks an SLA breached or at risk, nothing without an SLA', () => {
    const { container } = render(<><SlaBadge state="SLA breached" /><SlaBadge state="SLA at risk" /><SlaBadge state="No SLA" /></>)
    expect(screen.getByText('SLA breached').className).toContain('t-bad')
    expect(screen.getByText('SLA at risk').className).toContain('t-wait')
    expect(container.querySelectorAll('.badge').length).toBe(2)
  })
})
