import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it } from 'vitest'
import { json, renderApp, stubApi, stubUpload } from '../../test/renderApp'
import { POLL_INTERVAL_MS, type ImportBatch } from './importsApi'

const pending: ImportBatch = {
  id: 'b1', dataSourceId: 's1', fileName: 'ventas_noviembre.csv', status: 'Pending', totalRows: 0, validRows: 0, invalidRows: 0,
  rejectionReason: null, uploadedBy: 'Analista (sin sesión)', createdAt: '2026-12-19T15:00:00Z',
}
const processed: ImportBatch = { ...pending, status: 'Processed', totalRows: 12, validRows: 7, invalidRows: 5 }
const issues = {
  batchId: 'b1', total: 5, byRule: { R1: 1, R2: 1, R3: 1, R4: 1, R5: 1 },
  items: [{ rowNumber: 4, ruleCode: 'R1', column: 'cliente', value: '', message: 'La columna cliente es obligatoria.' }],
}
const source = { id: 's1', code: 'VENTAS', name: 'Ventas de la tienda', kind: 'Sales', isActive: true, createdAt: '2026-12-19T15:00:00Z' }

it('pregunta mientras el lote está Pendiente y, al terminar, muestra sus errores', async () => {
  let asked = 0
  stubApi({
    '/api/imports/b1': () => json(++asked < 2 ? pending : processed),
    '/api/imports/b1/issues': () => json(issues),
    '/api/imports': () => json([processed]),
  })
  renderApp('/importaciones/b1')

  expect(await screen.findByRole('status', { name: 'Procesando el lote' })).toBeInTheDocument()
  expect(await screen.findByText('La columna cliente es obligatoria.')).toBeInTheDocument()
  expect(screen.getByText('R3 · 1')).toBeInTheDocument()
  expect(screen.queryByRole('status', { name: 'Procesando el lote' })).not.toBeInTheDocument()
  // Terminado, se deja de preguntar: pasa más de un intervalo y no hay otra petición
  await new Promise((wait) => setTimeout(wait, POLL_INTERVAL_MS * 1.5))
  expect(asked).toBe(2)
})

it('un lote rechazado dice por qué', async () => {
  stubApi({ '/api/imports/b1': () => json({ ...pending, status: 'Rejected', rejectionReason: 'Faltan las columnas: valor.' }) })
  renderApp('/importaciones/b1')

  expect(await screen.findByText(/Faltan las columnas: valor\./)).toBeInTheDocument()
})

it('subir un archivo lleva a la pantalla de su lote', async () => {
  const user = userEvent.setup()
  stubUpload({ status: 202, body: pending })
  stubApi({ '/api/data-sources': () => json([source]), '/api/imports': () => json([]), '/api/imports/b1': () => json(pending) })
  renderApp('/importaciones')

  await user.click(await screen.findByLabelText('Fuente de datos'))
  await user.click(await screen.findByRole('option', { name: 'Ventas de la tienda · VENTAS' }))
  await user.upload(screen.getByLabelText('Elegir archivo'), new File(['pedido'], 'ventas_noviembre.csv'))

  expect(await screen.findByRole('heading', { name: 'ventas_noviembre.csv' })).toBeInTheDocument()
})

it('un archivo que no se puede importar ni siquiera se envía', async () => {
  const user = userEvent.setup({ applyAccept: false })
  const sent = stubUpload({ status: 202, body: pending })
  stubApi({ '/api/data-sources': () => json([source]), '/api/imports': () => json([]) })
  renderApp('/importaciones')

  await user.click(await screen.findByLabelText('Fuente de datos'))
  await user.click(await screen.findByRole('option', { name: 'Ventas de la tienda · VENTAS' }))
  await user.upload(screen.getByLabelText('Elegir archivo'), new File(['%PDF'], 'informe.pdf'))

  expect(await screen.findByText('Solo se aceptan archivos .csv y .xlsx.')).toBeInTheDocument()
  expect(sent).toHaveLength(0)
})
