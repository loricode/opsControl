import SearchIcon from '@mui/icons-material/Search'
import { Box, Card, Chip, InputAdornment, MenuItem, Skeleton, Stack, TextField } from '@mui/material'
import { DataGrid, type GridColDef, type GridSortModel } from '@mui/x-data-grid'
import { esES } from '@mui/x-data-grid/locales'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useMemo, useState } from 'react'
import { ErrorNotice } from '../../shared/ui/ErrorNotice'
import { PageHeader } from '../../shared/ui/PageHeader'
import { IncidentDrawer } from './IncidentDrawer'
import { priorityLabels, statusColors, statusLabels } from './incidentLabels'
import { incidentsQuery, type Incident, type IncidentSearch } from './incidentsApi'
import { PAGE_SIZES, useInboxParams } from './useInboxParams'

/** Cuánto se espera desde la última tecla antes de buscar. */
export const SEARCH_DELAY_MS = 300

const dateTime = new Intl.DateTimeFormat('es-CO', { dateStyle: 'short', timeStyle: 'short' })

// Solo estas columnas se pueden ordenar, porque solo para ellas sabe ordenar la API
const sortFields: Record<string, NonNullable<IncidentSearch['sort']>> = { priority: 'Priority', createdAt: 'CreatedAt', reference: 'Reference' }

const columns: GridColDef<Incident>[] = [
  {
    field: 'priority', headerName: 'Prioridad', width: 110,
    renderCell: ({ row }) => <Chip size="small" variant="outlined" label={priorityLabels[row.priority].label} sx={{ color: priorityLabels[row.priority].color, borderColor: priorityLabels[row.priority].color }} />,
  },
  { field: 'ruleCode', headerName: 'Regla', width: 80, sortable: false },
  { field: 'reference', headerName: 'Pedido', width: 120 },
  { field: 'title', headerName: 'Qué pasa', flex: 1, minWidth: 260, sortable: false },
  {
    field: 'status', headerName: 'Estado', width: 130, sortable: false,
    renderCell: ({ row }) => <Chip size="small" label={statusLabels[row.status]} sx={{ color: statusColors[row.status] }} />,
  },
  { field: 'assignedTo', headerName: 'Responsable', width: 140, sortable: false, valueFormatter: (value: string | null) => value ?? '—' },
  { field: 'createdAt', headerName: 'Abierta', width: 175, valueFormatter: (value: string) => dateTime.format(new Date(value)) },
]

export function IncidentsPage() {
  const { search, selectedId, update } = useInboxParams()
  const { data, error, isFetching, refetch } = useQuery(incidentsQuery(search))

  // Lo escrito se muestra al instante; la búsqueda se lanza cuando se deja de escribir, no con cada tecla
  const [text, setText] = useState(search.search ?? '')
  useEffect(() => {
    if (text.trim() === (search.search ?? '')) return
    const timer = setTimeout(() => update({ buscar: text.trim() || undefined }, { replace: true }), SEARCH_DELAY_MS)
    return () => clearTimeout(timer)
  }, [text, search.search, update])

  // useMemo: el mismo objeto mientras no cambie el orden. Uno nuevo en cada render le dice a la tabla
  // "cambió el orden", y ante un orden nuevo la tabla vuelve, como debe, a la primera página
  const sortModel = useMemo<GridSortModel>(
    () => [{ field: Object.keys(sortFields).find((key) => sortFields[key] === search.sort) ?? 'priority', sort: search.desc ? 'desc' : 'asc' }],
    [search.sort, search.desc])
  const paginationModel = useMemo(() => ({ page: (search.page ?? 1) - 1, pageSize: search.pageSize ?? 25 }), [search.page, search.pageSize])

  return (
    <>
      <PageHeader title="Incidencias" description="Lo que hay que revisar, lo más urgente primero. Los filtros quedan en la dirección: se comparten con un enlace." />

      <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} sx={{ mb: 2.5 }}>
        <TextField
          label="Buscar" placeholder="Pedido o texto del problema" value={text} onChange={(event) => setText(event.target.value)}
          sx={{ flex: 1 }} slotProps={{ input: { startAdornment: <InputAdornment position="start"><SearchIcon /></InputAdornment> }, htmlInput: { maxLength: 100 } }}
        />
        <TextField select label="Estado" value={search.status ?? 'todas'} onChange={(event) => update({ estado: event.target.value === 'Open' ? undefined : event.target.value })} sx={{ minWidth: 180 }}>
          <MenuItem value="todas">Todas</MenuItem>
          {Object.entries(statusLabels).map(([value, label]) => <MenuItem key={value} value={value}>{label}</MenuItem>)}
        </TextField>
        <TextField select label="Prioridad" value={search.priority ?? ''} onChange={(event) => update({ prioridad: event.target.value || undefined })} sx={{ minWidth: 160 }}>
          <MenuItem value="">Todas</MenuItem>
          {Object.entries(priorityLabels).map(([value, { label }]) => <MenuItem key={value} value={value}>{label}</MenuItem>)}
        </TextField>
      </Stack>

      {/* La tabla espera al primer total: si nace con 0 filas, "corrige" la página 2 de un enlace a la 1 */}
      {!data ? (error ? <ErrorNotice error={error} onRetry={() => void refetch()} /> : <Skeleton variant="rounded" height={640} sx={{ borderRadius: '20px' }} />) : (
        <Card>
          <Box sx={{ height: 640 }}>
            <DataGrid
              rows={data.items}
              columns={columns}
              // Todo lo hace el servidor: la tabla solo dibuja la página que le llega y avisa de lo que se pide
              paginationMode="server" sortingMode="server" rowCount={data.total}
              paginationModel={paginationModel}
              onPaginationModelChange={({ page, pageSize }) => update({ pagina: page > 0 ? String(page + 1) : undefined, porPagina: pageSize === 25 ? undefined : String(pageSize) }, { resetPage: false })}
              sortModel={sortModel}
              onSortModelChange={([sort]) => update({ orden: sort && sort.field !== 'priority' ? sortFields[sort.field] : undefined, desc: sort?.sort === 'desc' ? 'true' : undefined })}
              pageSizeOptions={PAGE_SIZES}
              loading={isFetching}
              onRowClick={({ row }) => update({ id: row.id }, { resetPage: false })}
              disableColumnFilter disableRowSelectionOnClick
              localeText={{ ...esES.components.MuiDataGrid.defaultProps.localeText, noRowsLabel: 'No hay incidencias con estos filtros.' }}
              sx={{ border: 0, '& .MuiDataGrid-row': { cursor: 'pointer' } }}
            />
          </Box>
        </Card>
      )}

      <IncidentDrawer id={selectedId} onClose={() => update({ id: undefined }, { resetPage: false })} />
    </>
  )
}
