import { queryOptions } from '@tanstack/react-query'
import { api, unwrap, type Schemas } from '../../shared/api/client'

export type ImportBatch = Schemas['ImportBatchDto']

// Claves jerárquicas: invalidar ['imports'] refresca la lista y todos los lotes de una vez
export const importsQuery = queryOptions({
  queryKey: ['imports', 'list'],
  queryFn: ({ signal }) => unwrap(api.GET('/api/imports', { signal })),
})

/** Cada cuánto se pregunta por un lote Pendiente. */
export const POLL_INTERVAL_MS = 1000

export const importQuery = (id: string) => queryOptions({
  queryKey: ['imports', 'detail', id],
  queryFn: ({ signal }) => unwrap(api.GET('/api/imports/{id}', { params: { path: { id } }, signal })),
  // Sondeo: mientras el servidor lo procesa, se vuelve a preguntar; en cuanto termina, se deja de preguntar
  refetchInterval: (query) => (query.state.data?.status === 'Pending' ? POLL_INTERVAL_MS : false),
})

export const importIssuesQuery = (id: string) => queryOptions({
  queryKey: ['imports', 'detail', id, 'issues'],
  queryFn: ({ signal }) => unwrap(api.GET('/api/imports/{id}/issues', { params: { path: { id } }, signal })),
})
