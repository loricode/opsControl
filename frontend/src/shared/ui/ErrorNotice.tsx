import { Alert, AlertTitle, Button, Typography } from '@mui/material'
import { ApiError } from '../api/client'

interface ErrorNoticeProps {
  error: Error
  onRetry: () => void
}

/** Un error siempre dice qué pasó y qué hacer. El traceId es lo que el usuario copia al pedir ayuda. */
export function ErrorNotice({ error, onRetry }: ErrorNoticeProps) {
  const known = error instanceof ApiError ? error : null
  return (
    <Alert severity="error" variant="outlined" action={<Button color="inherit" onClick={onRetry}>Reintentar</Button>}>
      <AlertTitle>{known?.title ?? 'Error inesperado'}</AlertTitle>
      {known?.message ?? 'La aplicación no pudo completar la operación.'}
      {known?.traceId && (
        <Typography variant="caption" component="p" sx={{ mt: 1, fontFamily: 'monospace', opacity: 0.8 }}>
          traceId: {known.traceId}
        </Typography>
      )}
    </Alert>
  )
}
