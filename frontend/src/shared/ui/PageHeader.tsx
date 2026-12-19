import { Box, Stack, Typography } from '@mui/material'
import type { ReactNode } from 'react'

interface PageHeaderProps {
  title: string
  description: string
  /** Un botón a la derecha del título: la acción principal de la pantalla. */
  action?: ReactNode
}

// <title> dentro de un componente: React 19 lo sube solo al <head>
export function PageHeader({ title, description, action }: PageHeaderProps) {
  return (
    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ mb: 4, alignItems: { sm: 'flex-end' } }}>
      <title>{`${title} · OpsControl`}</title>
      <Stack spacing={1} sx={{ flex: 1 }}>
        <Typography variant="h1" sx={{ fontSize: { xs: 32, md: 44 } }}>{title}</Typography>
        <Typography sx={{ color: 'text.secondary', maxWidth: 620 }}>{description}</Typography>
      </Stack>
      {action && <Box sx={{ flex: 'none' }}>{action}</Box>}
    </Stack>
  )
}
