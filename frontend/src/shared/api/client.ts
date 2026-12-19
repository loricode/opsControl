import createClient from 'openapi-fetch'
import type { components, paths } from './schema'

// Los tipos salen de schema.d.ts, generado desde /openapi/v1.json (npm run api:types).
// Rutas, parámetros y respuestas se comprueban al compilar: si la API cambia, aquí deja de compilar
export type Schemas = components['schemas']
export type ApiPaths = paths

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
  /** Solo en un 400 de validación: los mensajes de cada campo, con el nombre del campo en camelCase. */
  readonly fieldErrors: Record<string, string[]>

  constructor(status: number, title: string, detail: string, traceId?: string, fieldErrors: Record<string, string[]> = {}) {
    super(detail)
    this.name = 'ApiError'
    this.status = status
    this.title = title
    this.traceId = traceId
    this.fieldErrors = fieldErrors
  }
}

interface Problem {
  title?: string
  detail?: string
  traceId?: string
  errors?: Record<string, string[]>
}

// El JSON viaja en camelCase, pero la validación de .NET nombra los campos como en C#: "Code", no "code"
const camelCase = (name: string) => name.charAt(0).toLowerCase() + name.slice(1)

/** De la respuesta de error a ApiError. Si no es un ProblemDetails, no contestó nuestra API: Vite o Nginx. */
export function toApiError(status: number, body: unknown): ApiError {
  const problem = body as Problem | undefined
  if (!problem?.title) return unreachable()
  const fields = Object.fromEntries(Object.entries(problem.errors ?? {}).map(([name, messages]) => [camelCase(name), messages]))
  return new ApiError(status, problem.title, problem.detail ?? 'Revisa los campos marcados.', problem.traceId, fields)
}

export const unreachable = () => new ApiError(0, 'Sin conexión con el servidor', 'No se pudo contactar con la API. Comprueba que esté encendida y vuelve a intentarlo.')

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

  throw toApiError(reply.response.status, reply.error)
}
