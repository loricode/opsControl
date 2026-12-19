import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api, unwrap, type Schemas } from '../../shared/api/client'
import { toCreateRequest, type SourceForm } from './sourceForm'

export type DataSource = Schemas['DataSourceDto']

// La clave identifica estos datos en la caché: quien pida lo mismo recibe lo mismo, sin otra petición
export const sourcesQuery = queryOptions({
  queryKey: ['data-sources'],
  queryFn: ({ signal }) => unwrap(api.GET('/api/data-sources', { signal })),
})

export function useCreateSource() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (form: SourceForm) => unwrap(api.POST('/api/data-sources', { body: toCreateRequest(form) })),
    // La lista que hay en caché ya no es verdad: se marca como vieja y quien la esté mostrando la vuelve a pedir
    onSuccess: () => queryClient.invalidateQueries({ queryKey: sourcesQuery.queryKey }),
  })
}
