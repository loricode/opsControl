import { Card, Skeleton, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { ErrorNotice } from '../../shared/ui/ErrorNotice'
import { PageHeader } from '../../shared/ui/PageHeader'
import { sourcesQuery } from '../sources/sourcesApi'
import { BatchStatusChip } from './BatchStatusChip'
import { importsQuery } from './importsApi'
import { UploadPanel } from './UploadPanel'

const dateFormat = new Intl.DateTimeFormat('es-CO', { dateStyle: 'medium', timeStyle: 'short' })

function RecentImports() {
  const imports = useQuery(importsQuery)
  // La misma consulta que la pantalla de fuentes: si ya está en caché, no hay otra petición
  const sources = useQuery(sourcesQuery)
  const codeOf = (id: string) => sources.data?.find((source) => source.id === id)?.code ?? '—'

  if (imports.isPending) return <Skeleton variant="rounded" height={160} sx={{ borderRadius: '20px' }} />
  if (!imports.data) return <ErrorNotice error={imports.error} onRetry={() => void imports.refetch()} />
  if (imports.data.length === 0) return <Typography sx={{ color: 'text.secondary' }}>Todavía no se ha subido ningún archivo.</Typography>

  return (
    <TableContainer component={Card}>
      <Table aria-label="Últimos lotes">
        <TableHead>
          <TableRow><TableCell>Archivo</TableCell><TableCell>Fuente</TableCell><TableCell>Estado</TableCell><TableCell align="right">Filas</TableCell><TableCell align="right">Con error</TableCell><TableCell>Subido</TableCell></TableRow>
        </TableHead>
        <TableBody>
          {imports.data.map((batch) => (
            <TableRow key={batch.id} hover>
              <TableCell><Link to={`/importaciones/${batch.id}`} style={{ color: 'inherit', fontWeight: 600 }}>{batch.fileName}</Link></TableCell>
              <TableCell>{codeOf(batch.dataSourceId)}</TableCell>
              <TableCell><BatchStatusChip status={batch.status} /></TableCell>
              <TableCell align="right">{batch.totalRows.toLocaleString('es-CO')}</TableCell>
              <TableCell align="right">{batch.invalidRows.toLocaleString('es-CO')}</TableCell>
              <TableCell>{dateFormat.format(new Date(batch.createdAt))}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  )
}

export function ImportsPage() {
  return (
    <>
      <PageHeader title="Importaciones" description="Sube los archivos de ventas o de facturación. Cada uno se valida con las reglas de su fuente." />
      <UploadPanel />
      <Typography variant="h6" component="h2" sx={{ mb: 2 }}>Últimos lotes</Typography>
      <RecentImports />
    </>
  )
}
