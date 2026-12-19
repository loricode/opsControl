import { keepPreviousData, queryOptions } from '@tanstack/react-query'
import { api, unwrap, type ApiPaths, type Schemas } from '../../shared/api/client'

export type Incident = Schemas['IncidentDto']
// Los filtros que acepta la API, tal como los declara su contrato
export type IncidentSearch = NonNullable<ApiPaths['/api/incidents']['get']['parameters']['query']>

export const incidentsQuery = (search: IncidentSearch) => queryOptions({
  // Los filtros forman parte de la clave: cada combinación es una entrada distinta en la caché
  queryKey: ['incidents', 'search', search],
  queryFn: ({ signal }) => unwrap(api.GET('/api/incidents', { params: { query: search }, signal })),
  // Mientras llega la página nueva se sigue viendo la anterior: la tabla no parpadea ni salta de altura
  placeholderData: keepPreviousData,
})

export const incidentQuery = (id: string) => queryOptions({
  queryKey: ['incidents', 'detail', id],
  queryFn: ({ signal }) => unwrap(api.GET('/api/incidents/{id}', { params: { path: { id } }, signal })),
})
