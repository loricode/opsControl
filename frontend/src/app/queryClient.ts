import { QueryClient } from '@tanstack/react-query'
import { ApiError } from '../shared/api/client'

export const createQueryClient = () =>
  new QueryClient({
    defaultOptions: {
      queries: {
        // Durante 30 s los datos se consideran frescos: volver a una pantalla no repite la petición
        staleTime: 30_000,
        // Un 404 o un 403 no se arreglan insistiendo; un corte de red o un 500, a veces sí
        retry: (failures, error) => {
          const isClientError = error instanceof ApiError && error.status >= 400 && error.status < 500
          return !isClientError && failures < 2
        },
      },
    },
  })
