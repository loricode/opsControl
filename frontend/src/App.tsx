import { AppBar, Box, Button, Card, CardContent, Chip, Container, Stack, Toolbar, Typography } from '@mui/material'
import ApiIcon from '@mui/icons-material/Api'
import StorageIcon from '@mui/icons-material/Storage'
import RefreshIcon from '@mui/icons-material/Refresh'
import MenuBookIcon from '@mui/icons-material/MenuBook'
import { useQuery } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { acentos } from './app/theme'
import { getJson, getText } from './shared/api/http'
import { IconBadge } from './shared/ui/IconBadge'
import { Logo } from './shared/ui/Logo'

interface SystemInfo {
  name: string
  version: string
  environment: string
}

type Estado = 'ok' | 'error' | 'cargando'

function FilaEstado({ icono, color, titulo, detalle, estado }: {
  icono: ReactNode; color: string; titulo: string; detalle: string; estado: Estado
}) {
  const chip = { ok: { label: 'En línea', color: 'success' }, error: { label: 'Sin conexión', color: 'error' }, cargando: { label: 'Comprobando…', color: 'default' } } as const
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center', py: 1.5 }}>
      <IconBadge color={color}>{icono}</IconBadge>
      <Box sx={{ flex: 1, minWidth: 0 }}>
        <Typography sx={{ fontWeight: 600 }}>{titulo}</Typography>
        <Typography variant="body2" color="text.secondary" noWrap>{detalle}</Typography>
      </Box>
      <Chip size="small" color={chip[estado].color} label={chip[estado].label} />
    </Stack>
  )
}

export default function App() {
  const info = useQuery({ queryKey: ['system-info'], queryFn: () => getJson<SystemInfo>('/api/system/info') })
  const health = useQuery({ queryKey: ['health'], queryFn: () => getText('/health'), refetchInterval: 10_000 })

  const estadoApi: Estado = info.isSuccess ? 'ok' : info.isError ? 'error' : 'cargando'
  const estadoDb: Estado = health.data === 'Healthy' ? 'ok' : health.isFetched ? 'error' : 'cargando'

  const reintentar = () => { void info.refetch(); void health.refetch() }

  return (
    <Box sx={{ minHeight: '100vh' }}>
      <AppBar position="sticky">
        <Toolbar sx={{ gap: 1.5 }}>
          <Logo size={30} />
          <Typography variant="h6" component="span" sx={{ fontWeight: 800, letterSpacing: '-0.02em' }}>
            Ops<Box component="span" sx={{ color: 'secondary.main' }}>Control</Box>
          </Typography>
        </Toolbar>
      </AppBar>

      <Container maxWidth="md" sx={{ py: { xs: 6, md: 10 } }}>
        <Stack spacing={1} sx={{ mb: 5 }}>
          <Typography variant="overline" sx={{ color: 'secondary.main', letterSpacing: '0.2em' }}>
            Centro de control de operaciones
          </Typography>
          <Typography variant="h2" component="h1" sx={{ fontSize: { xs: 36, md: 52 } }}>
            Datos confiables,{' '}
            <Box component="span" sx={{ background: `linear-gradient(90deg, ${acentos.violeta}, ${acentos.cian})`, backgroundClip: 'text', color: 'transparent' }}>
              sin revisar a mano
            </Box>
          </Typography>
          <Typography color="text.secondary" sx={{ maxWidth: 560 }}>
            Importa, valida y concilia la información de tus sistemas, y gestiona cada problema hasta resolverlo.
          </Typography>
        </Stack>

        <Card>
          <CardContent sx={{ p: { xs: 2.5, md: 3.5 } }}>
            <Typography variant="overline" color="text.secondary">Estado del sistema</Typography>
            <FilaEstado
              icono={<ApiIcon />} color={acentos.violeta} titulo="API" estado={estadoApi}
              detalle={info.isSuccess ? `${info.data.name} · ${info.data.environment} · v${info.data.version}` : 'OpsControl API'}
            />
            <FilaEstado
              icono={<StorageIcon />} color={acentos.cian} titulo="Base de datos" estado={estadoDb}
              detalle="PostgreSQL · se comprueba cada 10 segundos"
            />
            <Stack direction="row" spacing={1.5} sx={{ mt: 2.5 }}>
              <Button variant="contained" startIcon={<RefreshIcon />} onClick={reintentar}>Comprobar ahora</Button>
              {info.data?.environment === 'Development' && (
                <Button variant="outlined" color="secondary" startIcon={<MenuBookIcon />} href="http://localhost:5080/scalar" target="_blank">
                  Documentación de la API
                </Button>
              )}
            </Stack>
          </CardContent>
        </Card>
      </Container>
    </Box>
  )
}
