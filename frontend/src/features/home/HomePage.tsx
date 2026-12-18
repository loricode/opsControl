import ApiIcon from '@mui/icons-material/Api'
import MenuBookIcon from '@mui/icons-material/MenuBook'
import RefreshIcon from '@mui/icons-material/Refresh'
import StorageIcon from '@mui/icons-material/Storage'
import { Box, Button, Card, CardContent, Chip, Stack, Typography } from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { acentos } from '../../app/theme'
import { api, unwrap } from '../../shared/api/client'
import { getHealth } from '../../shared/api/health'
import { IconBadge } from '../../shared/ui/IconBadge'

type Status = 'ok' | 'error' | 'loading'

const chips = {
  ok: { label: 'En línea', color: 'success' },
  error: { label: 'Sin conexión', color: 'error' },
  loading: { label: 'Comprobando…', color: 'default' },
} as const

function StatusRow({ icon, color, title, detail, status }: { icon: ReactNode; color: string; title: string; detail: string; status: Status }) {
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center', py: 1.5 }}>
      <IconBadge color={color}>{icon}</IconBadge>
      <Box sx={{ flex: 1, minWidth: 0 }}>
        <Typography sx={{ fontWeight: 600 }}>{title}</Typography>
        <Typography variant="body2" noWrap sx={{ color: 'text.secondary' }}>{detail}</Typography>
      </Box>
      <Chip size="small" color={chips[status].color} label={chips[status].label} />
    </Stack>
  )
}

export function HomePage() {
  const info = useQuery({ queryKey: ['system-info'], queryFn: ({ signal }) => unwrap(api.GET('/api/system/info', { signal })) })
  const health = useQuery({ queryKey: ['health'], queryFn: ({ signal }) => getHealth(signal), refetchInterval: 10_000 })

  const apiStatus: Status = info.isSuccess ? 'ok' : info.isError ? 'error' : 'loading'
  const dbStatus: Status = health.isPending ? 'loading' : health.data && !health.isError ? 'ok' : 'error'

  return (
    <>
      <title>Inicio · OpsControl</title>
      <Stack spacing={1} sx={{ mb: 5 }}>
        <Typography variant="overline" sx={{ color: 'secondary.main', letterSpacing: '0.2em' }}>
          Centro de control de operaciones
        </Typography>
        <Typography variant="h1" sx={{ fontSize: { xs: 36, md: 52 } }}>
          Datos confiables,{' '}
          <Box component="span" sx={{ background: `linear-gradient(90deg, ${acentos.violeta}, ${acentos.cian})`, backgroundClip: 'text', color: 'transparent' }}>
            sin revisar a mano
          </Box>
        </Typography>
        <Typography sx={{ color: 'text.secondary', maxWidth: 560 }}>
          Importa, valida y concilia la información de tus sistemas, y gestiona cada problema hasta resolverlo.
        </Typography>
      </Stack>

      <Card>
        <CardContent sx={{ p: { xs: 2.5, md: 3.5 } }}>
          <Typography variant="overline" sx={{ color: 'text.secondary' }}>Estado del sistema</Typography>
          <StatusRow
            icon={<ApiIcon />} color={acentos.violeta} title="API" status={apiStatus}
            detail={info.data ? `${info.data.name} · ${info.data.environment} · v${info.data.version}` : 'OpsControl API'}
          />
          <StatusRow
            icon={<StorageIcon />} color={acentos.cian} title="Base de datos" status={dbStatus}
            detail="PostgreSQL · se comprueba cada 10 segundos"
          />
          <Stack direction="row" spacing={1.5} sx={{ mt: 2.5 }}>
            <Button variant="contained" startIcon={<RefreshIcon />} onClick={() => { void info.refetch(); void health.refetch() }}>
              Comprobar ahora
            </Button>
            {info.data?.environment === 'Development' && (
              <Button variant="outlined" color="secondary" startIcon={<MenuBookIcon />} href="http://localhost:5080/scalar" target="_blank">
                Documentación de la API
              </Button>
            )}
          </Stack>
        </CardContent>
      </Card>
    </>
  )
}
