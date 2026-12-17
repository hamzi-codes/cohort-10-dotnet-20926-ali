import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { tasksApi } from '../api/client'
import CsvActions from './CsvActions'

describe('CsvActions', () => {
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
    vi.unstubAllGlobals()
  })

  it('downloads the tasks that match the filters', async () => {
    const exportCsv = vi.spyOn(tasksApi, 'exportCsv').mockResolvedValue(new Blob(['Title']))
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {})
    URL.createObjectURL = vi.fn(() => 'blob:tasks')
    URL.revokeObjectURL = vi.fn()
    render(<CsvActions filters={{ status: 'Pending' }} onImported={() => {}} />)

    fireEvent.click(screen.getByRole('button', { name: 'Export CSV' }))

    await vi.waitFor(() => expect(click).toHaveBeenCalled())
    expect(exportCsv).toHaveBeenCalledWith({ status: 'Pending' })
    expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:tasks')
  })

  it('shows what was imported and which rows were skipped', async () => {
    vi.spyOn(tasksApi, 'importCsv').mockResolvedValue({ imported: 1, errors: [{ row: 3, message: 'Bad date.' }] })
    const onImported = vi.fn()
    render(<CsvActions filters={{}} onImported={onImported} />)

    fireEvent.change(screen.getByLabelText('Import CSV'), { target: { files: [new File(['Title'], 't.csv')] } })

    expect(await screen.findByText('Imported 1 task.')).toBeTruthy()
    expect(screen.getByText('Row 3: Bad date.')).toBeTruthy()
    expect(onImported).toHaveBeenCalled()
  })

  it('shows why a file was refused', async () => {
    vi.spyOn(tasksApi, 'importCsv').mockRejectedValue(new Error('The file is not valid CSV.'))
    render(<CsvActions filters={{}} onImported={() => {}} />)

    fireEvent.change(screen.getByLabelText('Import CSV'), { target: { files: [new File(['x'], 't.csv')] } })

    expect((await screen.findByRole('alert')).textContent).toBe('The file is not valid CSV.')
  })
})
