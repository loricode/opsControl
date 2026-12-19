import ArrowBackIcon from '@mui/icons-material/ArrowBack'
import { Alert, Box, Button, Card, CardContent, Chip, LinearProgress, Skeleton, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { Link, useParams } from 'react-router'
import { acentos } from '../../app/theme'
import { ErrorNotice } from '../../shared/ui/ErrorNotice'
import { PageHeader } from '../../shared/ui/PageHeader'
import { BatchStatusChip } from './BatchStatusChip'
import { importIssuesQuery, importQuery, type ImportBatch } from './importsApi'

function Stat({ label, value, color }: { label: string; value: number; color: string }) {
  return (
    <Card sx={{ flex: 1 }}>
      <CardContent>
        <Typography variant="overline" sx={{ color: 'text.secondary' }}>{label}</Typography>
        <Typography sx={{ fontSize: 36, fontWeight: 800, color }}>{value.toLocaleString('es-CO')}</Typography>
      </CardContent>
    </Card>
  )
}

function Issues({ batch }: { batch: ImportBatch }) {
  const issues = useQuery(importIssuesQuery(batch.id))
  if (issues.isPending) return <Skeleton variant="rounded" height={200} sx={{ borderRadius: '20px' }} />
  if (!issues.data) return <ErrorNotice error={issues.error} onRetry={() => void issues.refetch()} />

  const { total, byRule, items } = issues.data
  if (total === 0) return <Alert severity="success" variant="outlined">Todas las filas pasaron las reglas de validación.</Alert>

  return (
    <Stack spacing={2}>
      <Stack direction="row" spacing={1} sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
        <Typography variant="h6" component="h2" sx={{ mr: 1 }}>Errores por regla</Typography>
        {Object.entries(byRule).map(([rule, count]) => <Chip key={rule} label={`${rule} · ${count}`} variant="outlined" color="warning" />)}
      </Stack>
      {/* La lista llega cortada en 500: se dice, para que nadie crea que son todos */}
      {items.length < total && <Typography variant="body2" sx={{ color: 'text.secondary' }}>Se muestran los primeros {items.length} de {total} errores.</Typography>}
      <TableContainer component={Card}>
        <Table size="small" aria-label="Errores del lote">
          <TableHead>
            <TableRow><TableCell align="right">Fila</TableCell><TableCell>Regla</TableCell><TableCell>Columna</TableCell><TableCell>Valor</TableCell><TableCell>Qué pasa</TableCell></TableRow>
          </TableHead>
          <TableBody>
            {items.map((issue) => (
              <TableRow key={`${issue.rowNumber}-${issue.ruleCode}-${issue.column}`}>
                <TableCell align="right">{issue.rowNumber}</TableCell>
                <TableCell>{issue.ruleCode}</TableCell>
                <TableCell>{issue.column}</TableCell>
                <TableCell sx={{ fontFamily: 'monospace' }}>{issue.value || '(vacío)'}</TableCell>
                <TableCell>{issue.message}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
    </Stack>
  )
}

export function ImportDetailPage() {
  const { batchId = '' } = useParams()
  const queryClient = useQueryClient()
  const { data: batch, error, isPending, refetch } = useQuery(importQuery(batchId))
  const finished = batch && batch.status !== 'Pending'

  // Cuando el lote termina, la lista de lotes que hay en caché quedó vieja
  useEffect(() => {
    if (finished) void queryClient.invalidateQueries({ queryKey: ['imports', 'list'] })
  }, [finished, queryClient])

  const back = <Button component={Link} to="/importaciones" startIcon={<ArrowBackIcon />}>Importaciones</Button>
  if (isPending) return <Skeleton variant="rounded" height={240} sx={{ borderRadius: '20px' }} />
  if (!batch) return <><Box sx={{ mb: 2 }}>{back}</Box><ErrorNotice error={error} onRetry={() => void refetch()} /></>

  return (
    <>
      <Box sx={{ mb: 1 }}>{back}</Box>
      <PageHeader title={batch.fileName} description={`Subido por ${batch.uploadedBy}.`} action={<BatchStatusChip status={batch.status} />} />

      {batch.status === 'Pending' && (
        <Box role="status" aria-label="Procesando el lote" sx={{ mb: 3 }}>
          <LinearProgress color="secondary" />
          <Typography variant="body2" sx={{ color: 'text.secondary', mt: 1 }}>Validando las filas… esta pantalla se actualiza sola.</Typography>
        </Box>
      )}
      {batch.status === 'Rejected' && <Alert severity="error" variant="outlined">El archivo no se pudo importar. {batch.rejectionReason}</Alert>}
      {batch.status === 'Processed' && (
        <Stack spacing={3}>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <Stat label="Filas" value={batch.totalRows} color={acentos.azul} />
            <Stat label="Válidas" value={batch.validRows} color={acentos.verde} />
            <Stat label="Con error" value={batch.invalidRows} color={batch.invalidRows ? acentos.ambar : acentos.verde} />
          </Stack>
          <Issues batch={batch} />
        </Stack>
      )}
    </>
  )
}
