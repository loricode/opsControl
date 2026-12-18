import { fireEvent, screen } from '@testing-library/react'
import { expect, it } from 'vitest'
import { json, renderApp, stubApi } from '../test/renderApp'

const system = {
  '/api/system/info': () => json({ name: 'OpsControl API', version: '1.0.0.0', environment: 'Production' }),
  '/health': () => new Response('Healthy'),
  '/api/data-sources': () => json([]),
}

it('el menú lleva a la pantalla y marca dónde estás', async () => {
  stubApi(system)
  renderApp('/')

  expect(await screen.findByRole('link', { name: 'Inicio' })).toHaveAttribute('aria-current', 'page')
  fireEvent.click(screen.getByRole('link', { name: 'Fuentes de datos' }))

  expect(await screen.findByRole('heading', { name: 'Fuentes de datos' })).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Fuentes de datos' })).toHaveAttribute('aria-current', 'page')
  expect(screen.getByRole('link', { name: 'Inicio' })).not.toHaveAttribute('aria-current')
})

it('el inicio distingue la API de la base de datos', async () => {
  stubApi({ ...system, '/health': () => new Response('Unhealthy', { status: 503 }) })
  renderApp('/')

  expect(await screen.findByText('En línea')).toBeInTheDocument()
  expect(await screen.findByText('Sin conexión')).toBeInTheDocument()
})

it('una ruta que no existe conserva el menú para poder salir', async () => {
  stubApi(system)
  renderApp('/no-existe')

  expect(await screen.findByRole('heading', { name: 'Esta página no existe' })).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Inicio' })).toBeInTheDocument()
})
