import { act, renderHook } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { useCursorPagination } from './useCursorPagination'

describe('useCursorPagination', () => {
  it('starts on the first page without a cursor', () => {
    const { result } = renderHook(() => useCursorPagination())

    expect(result.current.cursor).toBeUndefined()
    expect(result.current.pageIndex).toBe(0)
    expect(result.current.hasPrevious).toBe(false)
  })

  it('moves forward and back through visited cursors', () => {
    const { result } = renderHook(() => useCursorPagination())

    act(() => result.current.goToNext('c1'))
    act(() => result.current.goToNext('c2'))
    expect(result.current.cursor).toBe('c2')
    expect(result.current.pageIndex).toBe(2)
    expect(result.current.hasPrevious).toBe(true)

    act(() => result.current.goToPrevious())
    expect(result.current.cursor).toBe('c1')

    act(() => result.current.goToPrevious())
    expect(result.current.cursor).toBeUndefined()
    expect(result.current.hasPrevious).toBe(false)
  })

  it('stays on the first page when going back from it', () => {
    const { result } = renderHook(() => useCursorPagination())

    act(() => result.current.goToPrevious())

    expect(result.current.pageIndex).toBe(0)
  })

  it('reset returns to the first page', () => {
    const { result } = renderHook(() => useCursorPagination())
    act(() => result.current.goToNext('c1'))

    act(() => result.current.reset())

    expect(result.current.cursor).toBeUndefined()
    expect(result.current.pageIndex).toBe(0)
  })
})
