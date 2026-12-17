import { useState } from 'react'
import { tasksApi } from '../api/client'

const save = (blob, name) => {
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = name
  link.click()
  URL.revokeObjectURL(url)
}

/** Export of the filtered tasks and import from a file. */
export default function CsvActions({ filters, onImported }) {
  const [busy, setBusy] = useState(false)
  const [result, setResult] = useState(null)
  const [error, setError] = useState(null)

  const run = async (action) => {
    setBusy(true)
    setError(null)
    setResult(null)
    try {
      await action()
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(false)
    }
  }

  const exportFile = () => run(async () => save(await tasksApi.exportCsv(filters), 'tasks.csv'))

  const importFile = (event) => {
    const input = event.target
    const file = input.files?.[0]
    // Cleared so that picking the same file again imports it again.
    input.value = ''
    if (!file) return
    void run(async () => {
      setResult(await tasksApi.importCsv(file))
      onImported()
    })
  }

  return (
    <div className="csv">
      <div className="actions">
        <button type="button" className="secondary" disabled={busy} onClick={exportFile}>Export CSV</button>
        <label className="secondary file">
          Import CSV
          <input type="file" accept=".csv,text/csv" disabled={busy} onChange={importFile} />
        </label>
      </div>
      {error && <p className="error" role="alert">{error}</p>}
      {result && (
        <output className="card import-result">
          <p>Imported {result.imported} {result.imported === 1 ? 'task' : 'tasks'}.</p>
          {result.errors.length > 0 && (
            <ul>
              {result.errors.map((e) => <li key={e.row}>Row {e.row}: {e.message}</li>)}
            </ul>
          )}
        </output>
      )}
    </div>
  )
}
