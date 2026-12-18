import BillingIcon from '@mui/icons-material/ReceiptLong'
import SalesIcon from '@mui/icons-material/PointOfSale'
import { Box, Card, CardContent, Chip, Stack, Typography } from '@mui/material'
import type { ReactNode } from 'react'
import { acentos } from '../../app/theme'
import { IconBadge } from '../../shared/ui/IconBadge'
import type { DataSource } from './sourcesApi'

// Record sobre la unión generada: si la API añade un tipo de fuente, aquí falta una clave y no compila
const kinds: Record<DataSource['kind'], { label: string; color: string; icon: ReactNode }> = {
  Sales: { label: 'Ventas', color: acentos.violeta, icon: <SalesIcon /> },
  Billing: { label: 'Facturación', color: acentos.cian, icon: <BillingIcon /> },
}

const dateFormat = new Intl.DateTimeFormat('es-CO', { dateStyle: 'medium' })

export function SourceCard({ source }: { source: DataSource }) {
  const kind = kinds[source.kind]
  return (
    <Card component="article" aria-label={source.name} sx={{ opacity: source.isActive ? 1 : 0.6 }}>
      <CardContent sx={{ p: 3 }}>
        <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
          <IconBadge color={kind.color}>{kind.icon}</IconBadge>
          <Box sx={{ flex: 1, minWidth: 0 }}>
            <Typography variant="h6" component="h2" sx={{ lineHeight: 1.3 }}>{source.name}</Typography>
            <Typography variant="body2" noWrap sx={{ color: 'text.secondary' }}>{source.code} · {kind.label}</Typography>
          </Box>
          <Chip size="small" color={source.isActive ? 'success' : 'default'} label={source.isActive ? 'Activa' : 'Inactiva'} />
        </Stack>
        <Typography variant="caption" component="p" sx={{ color: 'text.secondary', mt: 2 }}>
          Creada el {dateFormat.format(new Date(source.createdAt))}
        </Typography>
      </CardContent>
    </Card>
  )
}
