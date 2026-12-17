import { describe, expect, it } from 'vitest'
import { isOverdue } from './format'

const now = new Date(2026, 11, 17, 15, 0)

describe('isOverdue', () => {
  it.each([
    ['2026-12-16', 'Pending', true],
    ['2026-12-17', 'Pending', false],
    ['2026-12-16', 'Completed', false],
    [null, 'Pending', false],
  ])('due %s while %s is %s', (dueDate, status, expected) => {
    expect(isOverdue({ dueDate, status }, now)).toBe(expected)
  })
})
