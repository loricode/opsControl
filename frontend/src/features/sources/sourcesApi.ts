import { queryOptions } from '@tanstack/react-query'
import { api, unwrap, type Schemas } from '../../shared/api/client'

export type DataSource = Schemas['DataSourceDto']

// La clave identifica estos datos en la caché: quien pida lo mismo recibe lo mismo, sin otra petición
export const sourcesQuery = queryOptions({
  queryKey: ['data-sources'],
  queryFn: ({ signal }) => unwrap(api.GET('/api/data-sources', { signal })),
})
