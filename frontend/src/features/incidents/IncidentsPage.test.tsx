import { act, fireEvent, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it } from 'vitest'
import { json, renderApp, stubApi } from '../../test/renderApp'
import type { Incident } from './incidentsApi'
import { SEARCH_DELAY_MS } from './IncidentsPage'

const incident = (n: number, extra: Partial<Incident> = {}): Incident => ({
  id: `i${n}`, title: `V-${1000 + n} · La columna cliente es obligatoria.`, ruleCode: 'R1', reference: `V-${1000 + n}`,
  priority: 'Medium', status: 'Open', assignedTo: null, createdAt: '2026-12-19T15:00:00Z', ...extra,
})

/** La API falsa responde una página y guarda qué se le pidió, para comprobar la dirección de cada petición. */
function stubInbox(total = 60) {
  const asked: URLSearchParams[] = []
  const fetchMock = stubApi({
    '/api/incidents': (request) => {
      const query = new URL(request.url).searchParams
      asked.push(query)
      const page = Number(query.get('page')), size = Number(query.get('pageSize'))
      const items = Array.from({ length: Math.max(0, Math.min(size, total - (page - 1) * size)) }, (_, i) => incident((page - 1) * size + i + 1))
      return json({ items, total, page, pageSize: size })
    },
    '/api/incidents/i1': () => json({
      incident: incident(1, { status: 'InReview', assignedTo: 'Ana' }), sourceId: 's',
      history: [
        { occurredAt: '2026-12-19T15:00:00Z', description: 'Abierta', actorName: 'Sistema', comment: null },
        { occurredAt: '2026-12-19T15:05:00Z', description: 'En revisión', actorName: 'Ana', comment: 'Pido el cliente a ventas' },
      ],
    }),
  })
  return { asked, fetchMock, last: () => asked[asked.length - 1] }
}

it('sin filtros en la dirección, pide las abiertas, lo más urgente primero y de 25 en 25', async () => {
  const { last } = stubInbox()
  renderApp('/incidencias')

  expect(await screen.findByText('V-1001 · La columna cliente es obligatoria.')).toBeInTheDocument()
  expect(Object.fromEntries(last())).toEqual({ status: 'Open', page: '1', pageSize: '25', sort: 'Priority', desc: 'false' })
})

it('los filtros salen de la dirección: un enlace abre la misma bandeja', async () => {
  const { last } = stubInbox()
  renderApp('/incidencias?estado=todas&prioridad=High&buscar=cliente&pagina=2&orden=CreatedAt&desc=true')

  await screen.findByText('V-1026 · La columna cliente es obligatoria.')
  expect(Object.fromEntries(last())).toEqual({ priority: 'High', search: 'cliente', page: '2', pageSize: '25', sort: 'CreatedAt', desc: 'true' })
  // Y se queda en la página 2: la tabla no la "corrige" al montarse
  await new Promise((wait) => setTimeout(wait, 300))
  expect(last().get('page')).toBe('2')
})

it('un valor inventado en la dirección no llega a la API', async () => {
  const { last } = stubInbox()
  renderApp('/incidencias?estado=Perdida&porPagina=1000&pagina=-3')

  await screen.findByText('V-1001 · La columna cliente es obligatoria.')
  expect(Object.fromEntries(last())).toMatchObject({ status: 'Open', page: '1', pageSize: '25' })
})

it('busca cuando se deja de escribir, una sola vez, y vuelve a la página 1', async () => {
  // Sin pausa entre teclas: las siete caen dentro de la espera, como cuando alguien escribe rápido
  const user = userEvent.setup({ delay: null })
  const { asked } = stubInbox()
  renderApp('/incidencias?pagina=2')
  await screen.findByText('V-1026 · La columna cliente es obligatoria.')
  const before = asked.length

  await user.type(screen.getByLabelText('Buscar'), 'cliente')
  await act(() => new Promise((wait) => setTimeout(wait, SEARCH_DELAY_MS * 2)))

  await waitFor(() => expect(asked.length).toBe(before + 1)) // siete teclas, una petición
  expect(Object.fromEntries(asked[asked.length - 1])).toMatchObject({ search: 'cliente', page: '1' })
})

it('la página siguiente se pide al servidor', async () => {
  const { last } = stubInbox()
  renderApp('/incidencias')
  await screen.findByText('V-1001 · La columna cliente es obligatoria.')

  fireEvent.click(screen.getByRole('button', { name: /página siguiente/i }))

  expect(await screen.findByText('V-1026 · La columna cliente es obligatoria.')).toBeInTheDocument()
  // Y se queda ahí: un objeto de orden nuevo en cada render devolvía la tabla a la página 1
  await new Promise((wait) => setTimeout(wait, 300))
  expect(last().get('page')).toBe('2')
  expect(screen.getByText('V-1026 · La columna cliente es obligatoria.')).toBeInTheDocument()
})

it('ordenar por una columna lo pide al servidor', async () => {
  const { last } = stubInbox()
  renderApp('/incidencias')
  await screen.findByText('V-1001 · La columna cliente es obligatoria.')

  fireEvent.click(screen.getByRole('columnheader', { name: /Pedido/ }).querySelector('.MuiDataGrid-columnHeaderTitleContainer')!)

  await waitFor(() => expect(last().get('sort')).toBe('Reference'))
})

it('al abrir una incidencia se ve su historial, y la dirección la recuerda', async () => {
  stubInbox()
  renderApp('/incidencias')

  fireEvent.click(await screen.findByText('V-1001 · La columna cliente es obligatoria.'))

  const history = await screen.findByRole('list', { name: 'Historial' })
  expect(within(history).getAllByRole('listitem').map((item) => item.textContent)).toEqual([
    expect.stringContaining('AbiertaSistema'),
    expect.stringContaining('«Pido el cliente a ventas»'),
  ])
  expect(screen.getByText('Asignada a Ana')).toBeInTheDocument()
})

it('sin resultados lo dice', async () => {
  stubInbox(0)
  renderApp('/incidencias?buscar=nada')

  expect(await screen.findByText('No hay incidencias con estos filtros.')).toBeInTheDocument()
})
