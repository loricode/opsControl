import { LinearProgress } from '@mui/material'
import type { RouteObject } from 'react-router'
import { HomePage } from '../features/home/HomePage'
import { AppLayout } from './AppLayout'
import { NotFoundPage, UnexpectedErrorPage } from './ErrorPages'

export const routes: RouteObject[] = [
  {
    // Sin path: solo aporta el marco (barra y menú). Las pantallas se pintan en su <Outlet />
    Component: AppLayout,
    // Al entrar directo por la URL de una pantalla diferida: qué se ve mientras llega su código
    HydrateFallback: LinearProgress,
    children: [
      {
        // Un fallo al pintar una pantalla se queda en la pantalla: el menú sigue ahí para salir
        ErrorBoundary: UnexpectedErrorPage,
        children: [
          { index: true, Component: HomePage },
          {
            path: 'fuentes',
            // Su código se descarga al entrar por primera vez, no al abrir la aplicación
            lazy: async () => ({ Component: (await import('../features/sources/SourcesPage')).SourcesPage }),
          },
          {
            path: 'importaciones',
            children: [
              { index: true, lazy: async () => ({ Component: (await import('../features/imports/ImportsPage')).ImportsPage }) },
              // El lote va en la dirección: se puede recargar, compartir o abrir en otra pestaña
              { path: ':batchId', lazy: async () => ({ Component: (await import('../features/imports/ImportDetailPage')).ImportDetailPage }) },
            ],
          },
          { path: 'incidencias', lazy: async () => ({ Component: (await import('../features/incidents/IncidentsPage')).IncidentsPage }) },
          { path: '*', Component: NotFoundPage },
        ],
      },
    ],
  },
]
