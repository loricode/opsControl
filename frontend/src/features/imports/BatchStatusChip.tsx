import { Chip } from '@mui/material'
import type { ImportBatch } from './importsApi'

const statuses: Record<ImportBatch['status'], { label: string; color: 'default' | 'success' | 'error' }> = {
  Pending: { label: 'Procesando…', color: 'default' },
  Processed: { label: 'Procesado', color: 'success' },
  Rejected: { label: 'Rechazado', color: 'error' },
}

export function BatchStatusChip({ status }: { status: ImportBatch['status'] }) {
  return <Chip size="small" color={statuses[status].color} label={statuses[status].label} />
}
