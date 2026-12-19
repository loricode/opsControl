import { useCallback } from 'react'
import { useSearchParams } from 'react-router'
import type { Schemas } from '../../shared/api/client'
import type { IncidentSearch } from './incidentsApi'

export const PAGE_SIZES = [10, 25, 50, 100]
const statuses: Schemas['IncidentStatus'][] = ['Open', 'InReview', 'Resolved', 'Discarded']
const priorities: Schemas['IncidentPriority'][] = ['High', 'Medium', 'Low']
const sorts = ['Priority', 'CreatedAt', 'Reference'] as const

// Lo que viene de la dirección no es de fiar: un valor desconocido se ignora en vez de llegar a la API
const pick = <T extends string>(value: string | null, allowed: readonly T[]) =>
  allowed.find((item) => item === value)

const positive = (value: string | null, fallback: number) => {
  const number = Number(value)
  return Number.isInteger(number) && number > 0 ? number : fallback
}

/**
 * Los filtros de la bandeja viven en la dirección, no en un useState: se comparten con un enlace,
 * sobreviven a una recarga y el botón Atrás del navegador los deshace.
 */
export function useInboxParams() {
  const [params, setParams] = useSearchParams()

  const pageSize = positive(params.get('porPagina'), 25)
  const search: IncidentSearch = {
    // Sin estado en la dirección, la bandeja muestra lo que espera trabajo: las abiertas. "todas" quita el filtro
    status: params.get('estado') === 'todas' ? undefined : pick(params.get('estado'), statuses) ?? 'Open',
    priority: pick(params.get('prioridad'), priorities),
    search: params.get('buscar')?.trim() || undefined,
    page: positive(params.get('pagina'), 1),
    pageSize: PAGE_SIZES.includes(pageSize) ? pageSize : 25,
    sort: pick(params.get('orden'), sorts) ?? 'Priority',
    desc: params.get('desc') === 'true',
  }

  /** Cambia unos parámetros y deja los demás. Cambiar un filtro vuelve a la página 1: la 7 quizá ya no existe. */
  // useCallback: la misma función en cada render; si cambiara, el efecto de la búsqueda se reiniciaría sin parar
  const update = useCallback((changes: Record<string, string | undefined>, { resetPage = true, replace = false } = {}) => {
    setParams((current) => {
      const next = new URLSearchParams(current)
      for (const [key, value] of Object.entries(changes)) {
        if (value === undefined || value === '') next.delete(key)
        else next.set(key, value)
      }
      if (resetPage && !('pagina' in changes)) next.delete('pagina')
      return next
    }, { replace })
  }, [setParams])

  return { search, selectedId: params.get('id'), update }
}
