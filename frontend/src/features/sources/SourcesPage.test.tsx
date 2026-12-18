import { fireEvent, screen, waitFor } from '@testing-library/react'
import { expect, it } from 'vitest'
import { json, renderApp, stubApi } from '../../test/renderApp'
import type { DataSource } from './sourcesApi'

const SOURCES = '/api/data-sources'
const sales: DataSource = { id: '1', code: 'VENTAS', name: 'Ventas de la tienda', kind: 'Sales', isActive: true, createdAt: '2026-12-18T15:00:00Z' }
const billing: DataSource = { id: '2', code: 'FACTURAS', name: 'Facturación electrónica', kind: 'Billing', isActive: false, createdAt: '2026-12-18T15:00:00Z' }

it('muestra cada fuente con su tipo y su estado', async () => {
  stubApi({ [SOURCES]: () => json([sales, billing]) })
  renderApp('/fuentes')

  expect(await screen.findByRole('article', { name: 'Ventas de la tienda' })).toHaveTextContent('VENTAS · VentasActiva')
  expect(screen.getByRole('article', { name: 'Facturación electrónica' })).toHaveTextContent('FACTURAS · FacturaciónInactiva')
})

it('sin fuentes lo dice, en vez de dejar la pantalla en blanco', async () => {
  stubApi({ [SOURCES]: () => json([]) })
  renderApp('/fuentes')

  expect(await screen.findByText(/Todavía no hay fuentes de datos/)).toBeInTheDocument()
})

it('ante un error muestra el motivo y el traceId, y reintentar lo arregla', async () => {
  let broken = true
  stubApi({
    [SOURCES]: () => broken
      ? json({ title: 'Error interno del servidor', detail: 'Ocurrió un error inesperado.', status: 500, traceId: '0HN7' }, 500)
      : json([sales]),
  })
  renderApp('/fuentes')

  expect(await screen.findByText('Error interno del servidor')).toBeInTheDocument()
  expect(screen.getByText('traceId: 0HN7')).toBeInTheDocument()

  broken = false
  fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }))
  expect(await screen.findByRole('article', { name: 'Ventas de la tienda' })).toBeInTheDocument()
})

it('con la API apagada habla de conexión, no de código', async () => {
  // Lo que contesta el proxy de Vite cuando nadie escucha en el 5080: un 502 sin cuerpo
  const fetchMock = stubApi({ [SOURCES]: () => new Response(null, { status: 502 }) })
  renderApp('/fuentes')

  expect(await screen.findByText('Sin conexión con el servidor')).toBeInTheDocument()
  expect(fetchMock).toHaveBeenCalledTimes(3) // el intento y dos reintentos
})

it('un error del cliente no se reintenta', async () => {
  const fetchMock = stubApi({ [SOURCES]: () => json({ title: 'Acción no permitida', detail: 'Pide acceso.', status: 403 }, 403) })
  renderApp('/fuentes')

  await waitFor(() => expect(screen.getByText('Acción no permitida')).toBeInTheDocument())
  expect(fetchMock).toHaveBeenCalledTimes(1)
})
