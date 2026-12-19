import { ThemeProvider } from '@mui/material'
import { QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { vi } from 'vitest'
import { createQueryClient } from '../app/queryClient'
import { routes } from '../app/router'
import { theme } from '../app/theme'

type Handler = (request: Request) => Response | Promise<Response>

export const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': status < 400 ? 'application/json' : 'application/problem+json' } })

/** Sustituye solo la red: cliente, caché, rutas y pantallas son los de verdad. */
export function stubApi(handlers: Record<string, Handler>) {
  const fetchMock = vi.fn(async (input: Request | string) => {
    const request = typeof input === 'string' ? new Request(new URL(input, window.location.origin)) : input
    const path = new URL(request.url).pathname
    // Una clave puede llevar el método delante: 'POST /api/data-sources'
    const handler = handlers[`${request.method} ${path}`] ?? handlers[path]
    if (!handler) throw new TypeError(`Petición inesperada: ${request.method} ${path}`)
    return handler(request)
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

/** La aplicación entera en la ruta pedida, sin esperas entre reintentos. */
export function renderApp(path: string) {
  const queryClient = createQueryClient()
  queryClient.setDefaultOptions({ queries: { ...queryClient.getDefaultOptions().queries, retryDelay: 0 } })
  return render(
    <ThemeProvider theme={theme}>
      <QueryClientProvider client={queryClient}>
        <RouterProvider router={createMemoryRouter(routes, { initialEntries: [path] })} />
      </QueryClientProvider>
    </ThemeProvider>,
  )
}

/** Un XMLHttpRequest de mentira para la subida: avanza el progreso y responde lo que se le pida. */
export function stubUpload(reply: { status: number; body: unknown }) {
  const sent: FormData[] = []
  class FakeUpload {
    onprogress: ((event: { lengthComputable: boolean; loaded: number; total: number }) => void) | null = null
  }
  class FakeXhr {
    upload = new FakeUpload()
    status = 0
    responseText = ''
    onload: (() => void) | null = null
    onerror: (() => void) | null = null
    open() {}
    send(form: FormData) {
      sent.push(form)
      queueMicrotask(() => {
        this.upload.onprogress?.({ lengthComputable: true, loaded: 50, total: 100 })
        this.status = reply.status
        this.responseText = JSON.stringify(reply.body)
        this.onload?.()
      })
    }
  }
  vi.stubGlobal('XMLHttpRequest', FakeXhr)
  return sent
}
