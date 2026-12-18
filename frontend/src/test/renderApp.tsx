import { ThemeProvider } from '@mui/material'
import { QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { vi } from 'vitest'
import { createQueryClient } from '../app/queryClient'
import { routes } from '../app/router'
import { theme } from '../app/theme'

type Handler = () => Response | Promise<Response>

export const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': status < 400 ? 'application/json' : 'application/problem+json' } })

/** Sustituye solo la red: cliente, caché, rutas y pantallas son los de verdad. */
export function stubApi(handlers: Record<string, Handler>) {
  const fetchMock = vi.fn(async (input: Request | string) => {
    const path = new URL(typeof input === 'string' ? input : input.url, window.location.origin).pathname
    const handler = handlers[path]
    if (!handler) throw new TypeError(`Petición inesperada: ${path}`)
    return handler()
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
