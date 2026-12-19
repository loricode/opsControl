import AddIcon from '@mui/icons-material/Add'
import { Alert, Box, Button, Skeleton } from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { ErrorNotice } from '../../shared/ui/ErrorNotice'
import { PageHeader } from '../../shared/ui/PageHeader'
import { CreateSourceDialog } from './CreateSourceDialog'
import { SourceCard } from './SourceCard'
import { sourcesQuery } from './sourcesApi'

const grid = { display: 'grid', gap: 2.5, gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' } } as const

// Cuatro finales posibles: cargando, error, vacía y con datos. Los cuatro se diseñan, no solo el último
function SourceList() {
  const { data, error, isPending, refetch } = useQuery(sourcesQuery)

  if (isPending)
    return (
      <Box sx={grid} role="status" aria-label="Cargando fuentes">
        {[0, 1].map((i) => <Skeleton key={i} variant="rounded" height={132} sx={{ borderRadius: '20px' }} />)}
      </Box>
    )

  // Si ya había datos, un fallo al refrescar no los borra de la pantalla
  if (!data) return <ErrorNotice error={error} onRetry={() => void refetch()} />

  if (data.length === 0)
    return <Alert severity="info" variant="outlined">Todavía no hay fuentes de datos. Crea la primera para empezar a importar archivos.</Alert>

  return <Box sx={grid}>{data.map((source) => <SourceCard key={source.id} source={source} />)}</Box>
}

export function SourcesPage() {
  const [creating, setCreating] = useState(false)
  return (
    <>
      <PageHeader
        title="Fuentes de datos"
        description="Los sistemas de los que llegan los archivos. Cada fuente sabe qué columnas espera y con qué reglas se valida."
        action={<Button variant="contained" startIcon={<AddIcon />} onClick={() => setCreating(true)}>Nueva fuente</Button>}
      />
      <SourceList />
      <CreateSourceDialog open={creating} onClose={() => setCreating(false)} />
    </>
  )
}
