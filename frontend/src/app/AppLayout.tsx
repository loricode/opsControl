import MenuIcon from '@mui/icons-material/Menu'
import { AppBar, Box, Container, Drawer, IconButton, LinearProgress, List, ListItemButton, ListItemIcon, ListItemText, Toolbar, Typography } from '@mui/material'
import { alpha } from '@mui/material/styles'
import { useState } from 'react'
import { NavLink, Outlet, useNavigation } from 'react-router'
import { Logo } from '../shared/ui/Logo'
import { navigation } from './navigation'
import { vidrio } from './theme'

const DRAWER_WIDTH = 260

const drawerPaper = {
  '& .MuiDrawer-paper': { ...vidrio, width: DRAWER_WIDTH, boxShadow: 'none', borderWidth: '0 1px 0 0', borderRadius: 0 },
} as const

function Menu({ onNavigate }: { onNavigate?: () => void }) {
  return (
    <List component="nav" aria-label="Principal" sx={{ px: 1.5, py: 2 }}>
      {navigation.map(({ path, label, icon, color }) => (
        // NavLink añade la clase "active" y aria-current="page" cuando la ruta coincide
        <ListItemButton
          key={path} component={NavLink} to={path} onClick={onNavigate}
          sx={{
            borderRadius: '12px', mb: 0.5, border: '1px solid transparent',
            '& .MuiListItemIcon-root': { color, minWidth: 40 },
            '&.active': { backgroundColor: alpha(color, 0.14), borderColor: alpha(color, 0.4), boxShadow: `0 0 24px ${alpha(color, 0.18)}` },
          }}
        >
          <ListItemIcon>{icon}</ListItemIcon>
          <ListItemText primary={label} slotProps={{ primary: { sx: { fontWeight: 600 } } }} />
        </ListItemButton>
      ))}
    </List>
  )
}

export function AppLayout() {
  const [menuOpen, setMenuOpen] = useState(false)
  const isLoadingPage = useNavigation().state !== 'idle'

  return (
    <Box sx={{ display: 'flex', minHeight: '100vh' }}>
      <AppBar position="fixed" sx={{ zIndex: (theme) => theme.zIndex.drawer + 1 }}>
        <Toolbar sx={{ gap: 1.5 }}>
          <IconButton aria-label="Abrir menú" edge="start" onClick={() => setMenuOpen(true)} sx={{ display: { md: 'none' } }}>
            <MenuIcon />
          </IconButton>
          <Logo size={30} />
          <Typography variant="h6" component="span" sx={{ fontWeight: 800, letterSpacing: '-0.02em' }}>
            Ops<Box component="span" sx={{ color: 'secondary.main' }}>Control</Box>
          </Typography>
        </Toolbar>
        {isLoadingPage && <LinearProgress color="secondary" sx={{ position: 'absolute', insetInline: 0, bottom: 0, height: 2 }} />}
      </AppBar>

      {/* En el móvil, el menú se abre encima; en escritorio está siempre a la vista. Decide el CSS, no JavaScript */}
      <Drawer variant="temporary" open={menuOpen} onClose={() => setMenuOpen(false)} sx={{ display: { md: 'none' }, ...drawerPaper }}>
        <Toolbar />
        <Menu onNavigate={() => setMenuOpen(false)} />
      </Drawer>
      <Drawer variant="permanent" sx={{ display: { xs: 'none', md: 'block' }, width: DRAWER_WIDTH, flexShrink: 0, ...drawerPaper }}>
        <Toolbar />
        <Menu />
      </Drawer>

      <Box component="main" sx={{ flex: 1, minWidth: 0 }}>
        <Toolbar />
        <Container maxWidth="lg" sx={{ py: { xs: 4, md: 6 } }}>
          <Outlet />
        </Container>
      </Box>
    </Box>
  )
}
