import { Stack, Typography } from '@mui/material'

interface PageHeaderProps {
  title: string
  description: string
}

// <title> dentro de un componente: React 19 lo sube solo al <head>
export function PageHeader({ title, description }: PageHeaderProps) {
  return (
    <Stack spacing={1} sx={{ mb: 4 }}>
      <title>{`${title} · OpsControl`}</title>
      <Typography variant="h1" sx={{ fontSize: { xs: 32, md: 44 } }}>{title}</Typography>
      <Typography sx={{ color: 'text.secondary', maxWidth: 620 }}>{description}</Typography>
    </Stack>
  )
}
