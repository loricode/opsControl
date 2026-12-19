import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it } from 'vitest'
import { json, renderApp, stubApi } from '../../test/renderApp'
import type { DataSource } from './sourcesApi'

const created: DataSource = { id: '9', code: 'INVENTARIO', name: 'Inventario de bodega', kind: 'Sales', isActive: true, createdAt: '2026-12-19T15:00:00Z' }

async function openDialog() {
  const user = userEvent.setup()
  renderApp('/fuentes')
  await user.click(await screen.findByRole('button', { name: 'Nueva fuente' }))
  return { user, dialog: await screen.findByRole('dialog', { name: 'Nueva fuente de datos' }) }
}

it('valida en el navegador, sin enviar nada', async () => {
  const fetchMock = stubApi({ 'GET /api/data-sources': () => json([]) })
  const { user, dialog } = await openDialog()

  await user.type(within(dialog).getByLabelText('Código'), 'ven tas')
  await user.type(within(dialog).getByLabelText('Nombre'), 'ER')
  await user.click(within(dialog).getByRole('button', { name: 'Crear fuente' }))

  expect(await within(dialog).findByText('El código solo admite letras, números, guion y guion bajo.')).toBeInTheDocument()
  expect(within(dialog).getByText('El nombre debe tener entre 3 y 120 caracteres.')).toBeInTheDocument()
  expect(fetchMock.mock.calls.some(([request]) => (request as Request).method === 'POST')).toBe(false)
})

it('un código repetido se marca en su campo, con el mensaje del servidor', async () => {
  stubApi({
    'GET /api/data-sources': () => json([]),
    'POST /api/data-sources': () => json({ title: 'Conflicto', detail: 'Ya existe una fuente con el código VENTAS.', status: 409 }, 409),
  })
  const { user, dialog } = await openDialog()

  await user.type(within(dialog).getByLabelText('Código'), 'ventas')
  await user.type(within(dialog).getByLabelText('Nombre'), 'Ventas de la tienda')
  await user.click(within(dialog).getByRole('button', { name: 'Crear fuente' }))

  expect(await within(dialog).findByText('Ya existe una fuente con el código VENTAS.')).toBeInTheDocument()
  expect(within(dialog).getByLabelText('Código')).toHaveFocus()
})

it('los errores por campo de la API llegan al campo aunque vengan en PascalCase', async () => {
  stubApi({
    'GET /api/data-sources': () => json([]),
    'POST /api/data-sources': () => json({ title: 'Hay datos inválidos en la solicitud.', status: 400, errors: { Name: ['Ese nombre no se admite.'] } }, 400),
  })
  const { user, dialog } = await openDialog()

  await user.type(within(dialog).getByLabelText('Código'), 'INV')
  await user.type(within(dialog).getByLabelText('Nombre'), 'Inventario')
  await user.click(within(dialog).getByRole('button', { name: 'Crear fuente' }))

  expect(await within(dialog).findByText('Ese nombre no se admite.')).toBeInTheDocument()
})

it('al crearla envía lo escrito, cierra el diálogo y la lista se vuelve a pedir', async () => {
  let saved: DataSource[] = []
  let body: unknown
  stubApi({
    'GET /api/data-sources': () => json(saved),
    'POST /api/data-sources': async (request) => { body = await request.json(); saved = [created]; return json(created, 201) },
  })
  const { user, dialog } = await openDialog()

  await user.type(within(dialog).getByLabelText('Código'), ' inventario ')
  await user.type(within(dialog).getByLabelText('Nombre'), 'Inventario de bodega')
  await user.click(within(dialog).getByLabelText('Tipo'))
  await user.click(await screen.findByRole('option', { name: 'Ventas' }))
  await user.click(within(dialog).getByRole('button', { name: 'Crear fuente' }))

  expect(await screen.findByRole('article', { name: 'Inventario de bodega' })).toBeInTheDocument()
  await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  expect(body).toEqual({ code: 'inventario', name: 'Inventario de bodega', kind: 'Sales' }) // Zod recortó los espacios
})
