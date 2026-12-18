import createClient from 'openapi-fetch'
import type { components, paths } from './schema'

// Los tipos salen de schema.d.ts, generado desde /openapi/v1.json (npm run api:types).
// Rutas, parámetros y respuestas se comprueban al compilar: si la API cambia, aquí deja de compilar
export type Schemas = components['schemas']

export const api = createClient<paths>({
  baseUrl: window.location.origin,
  // Se busca en cada llamada y no al cargar el módulo: así las pruebas pueden sustituirlo
  fetch: (request) => globalThis.fetch(request),
})

/** Un error de la API ya entendido: qué pasó, y el traceId para encontrarlo en los logs. */
export class ApiError extends Error {
  readonly status: number
  readonly title: string
  readonly traceId?: string

  constructor(status: number, title: string, detail: string, traceId?: string) {
    super(detail)
    this.name = 'ApiError'
    this.status = status
    this.title = title
    this.traceId = traceId
  }
}

const unreachable = () => new ApiError(0, 'Sin conexión con el servidor', 'No se pudo contactar con la API. Comprueba que esté encendida y vuelve a intentarlo.')

interface Reply<T> {
  data?: T
  error?: unknown
  response: Response
}

/** openapi-fetch devuelve { data, error }; TanStack Query espera que un fallo se lance. Este es el puente. */
export async function unwrap<T>(request: Promise<Reply<T>>): Promise<T> {
  let reply: Reply<T>
  try {
    reply = await request
  } catch (cause) {
    // Cancelar no es fallar: TanStack Query cancela la petición al salir de la pantalla
    if (cause instanceof DOMException && cause.name === 'AbortError') throw cause
    throw unreachable()
  }

  if (reply.response.ok) return reply.data as T

  // Nuestra API siempre responde ProblemDetails. Si el error no lo es, contestó otro: el proxy de Vite o Nginx
  const problem = reply.error as { title?: string; detail?: string; traceId?: string } | undefined
  if (!problem?.title) throw unreachable()
  throw new ApiError(reply.response.status, problem.title, problem.detail ?? 'No hay más detalles.', problem.traceId)
}
