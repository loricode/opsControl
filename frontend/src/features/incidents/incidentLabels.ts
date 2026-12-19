import { acentos } from '../../app/theme'
import type { Schemas } from '../../shared/api/client'

type Status = Schemas['IncidentStatus']
type Priority = Schemas['IncidentPriority']

// Record sobre las uniones del contrato: si la API añade un estado, aquí falta su texto y no compila
export const statusLabels: Record<Status, string> = {
  Open: 'Abierta',
  InReview: 'En revisión',
  Resolved: 'Resuelta',
  Discarded: 'Descartada',
}

export const priorityLabels: Record<Priority, { label: string; color: string }> = {
  High: { label: 'Alta', color: acentos.rojo },
  Medium: { label: 'Media', color: acentos.ambar },
  Low: { label: 'Baja', color: acentos.verde },
}

export const statusColors: Record<Status, string> = {
  Open: acentos.ambar,
  InReview: acentos.cian,
  Resolved: acentos.verde,
  Discarded: acentos.violeta,
}
