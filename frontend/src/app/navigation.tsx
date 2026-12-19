import HomeIcon from '@mui/icons-material/SpaceDashboard'
import SourcesIcon from '@mui/icons-material/Hub'
import ImportsIcon from '@mui/icons-material/UploadFile'
import IncidentsIcon from '@mui/icons-material/ReportProblem'
import type { ReactNode } from 'react'
import { acentos } from './theme'

export interface NavigationItem {
  path: string
  label: string
  icon: ReactNode
  color: string
}

// El menú es un dato: una pantalla nueva es una línea aquí y otra en router.tsx
export const navigation: NavigationItem[] = [
  { path: '/', label: 'Inicio', icon: <HomeIcon />, color: acentos.violeta },
  { path: '/fuentes', label: 'Fuentes de datos', icon: <SourcesIcon />, color: acentos.cian },
  { path: '/importaciones', label: 'Importaciones', icon: <ImportsIcon />, color: acentos.verde },
  { path: '/incidencias', label: 'Incidencias', icon: <IncidentsIcon />, color: acentos.ambar },
]
