import CloseIcon from '@mui/icons-material/Close'
import { Box, Chip, Drawer, IconButton, Skeleton, Stack, Typography } from '@mui/material'
import { alpha } from '@mui/material/styles'
import { useQuery } from '@tanstack/react-query'
import { vidrio } from '../../app/theme'
import { ErrorNotice } from '../../shared/ui/ErrorNotice'
import { priorityLabels, statusColors, statusLabels } from './incidentLabels'
import { incidentQuery } from './incidentsApi'

const dateTime = new Intl.DateTimeFormat('es-CO', { dateStyle: 'medium', timeStyle: 'short' })

function Detail({ id }: { id: string }) {
  // El historial solo se pide al abrir una: la bandeja no lo necesita para listar
  const { data, error, isPending, refetch } = useQuery(incidentQuery(id))
  if (isPending) return <Stack spacing={2}><Skeleton height={40} /><Skeleton variant="rounded" height={200} /></Stack>
  if (!data) return <ErrorNotice error={error} onRetry={() => void refetch()} />

  const { incident, history } = data
  return (
    <Stack spacing={3}>
      <Box>
        <Typography variant="overline" sx={{ color: 'text.secondary' }}>{incident.ruleCode} · {incident.reference || 'sin pedido'}</Typography>
        <Typography variant="h6" component="h2">{incident.title}</Typography>
      </Box>
      <Stack direction="row" spacing={1}>
        <Chip size="small" label={statusLabels[incident.status]} sx={{ color: statusColors[incident.status], borderColor: statusColors[incident.status] }} variant="outlined" />
        <Chip size="small" label={`Prioridad ${priorityLabels[incident.priority].label.toLowerCase()}`} variant="outlined" sx={{ color: priorityLabels[incident.priority].color, borderColor: priorityLabels[incident.priority].color }} />
        <Chip size="small" label={incident.assignedTo ? `Asignada a ${incident.assignedTo}` : 'Sin responsable'} />
      </Stack>
      <Box>
        <Typography variant="overline" sx={{ color: 'text.secondary' }}>Historial</Typography>
        {/* Una lista ordenada: es una secuencia en el tiempo, y así la lee también un lector de pantalla */}
        <Box component="ol" aria-label="Historial" sx={{ listStyle: 'none', p: 0, m: 0, mt: 1 }}>
          {history.map((event) => (
            <Box component="li" key={`${event.occurredAt}-${event.description}`} sx={{ position: 'relative', pl: 3, pb: 2.5, borderLeft: `2px solid ${alpha('#FFFFFF', 0.12)}`, ml: 1 }}>
              <Box sx={{ position: 'absolute', left: -7, top: 4, width: 12, height: 12, borderRadius: '50%', backgroundColor: 'secondary.main' }} />
              <Typography sx={{ fontWeight: 600 }}>{event.description}</Typography>
              <Typography variant="body2" sx={{ color: 'text.secondary' }}>{event.actorName} · {dateTime.format(new Date(event.occurredAt))}</Typography>
              {event.comment && <Typography variant="body2" sx={{ mt: 0.5, fontStyle: 'italic' }}>«{event.comment}»</Typography>}
            </Box>
          ))}
        </Box>
      </Box>
    </Stack>
  )
}

/** El detalle se abre encima de la bandeja: al cerrarlo, la tabla sigue en la misma página y con los mismos filtros. */
export function IncidentDrawer({ id, onClose }: { id: string | null; onClose: () => void }) {
  return (
    <Drawer anchor="right" open={!!id} onClose={onClose}
      slotProps={{ paper: { sx: { ...vidrio, width: { xs: '100%', sm: 460 }, p: 3, borderRadius: 0 } } }}>
      <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
        <Typography variant="overline" sx={{ color: 'secondary.main' }}>Incidencia</Typography>
        <IconButton aria-label="Cerrar" onClick={onClose}><CloseIcon /></IconButton>
      </Stack>
      {id && <Detail id={id} />}
    </Drawer>
  )
}
