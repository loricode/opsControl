import { Button, Stack, Typography } from '@mui/material'
import { Link } from 'react-router'

function MessagePage({ title, text }: { title: string; text: string }) {
  return (
    <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
      <title>{`${title} · OpsControl`}</title>
      <Typography variant="h1" sx={{ fontSize: { xs: 32, md: 44 } }}>{title}</Typography>
      <Typography sx={{ color: 'text.secondary' }}>{text}</Typography>
      <Button variant="contained" component={Link} to="/">Volver al inicio</Button>
    </Stack>
  )
}

export const NotFoundPage = () => (
  <MessagePage title="Esta página no existe" text="Puede que el enlace esté mal escrito o que la pantalla haya cambiado de sitio." />
)

export const UnexpectedErrorPage = () => (
  <MessagePage title="Algo falló en esta pantalla" text="El resto de la aplicación sigue funcionando. Si se repite, avisa a quien la administra." />
)
