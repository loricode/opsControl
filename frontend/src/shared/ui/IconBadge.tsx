import { Box } from '@mui/material'
import { alpha } from '@mui/material/styles'
import type { ReactNode } from 'react'

interface IconBadgeProps {
  color: string
  children: ReactNode
  size?: number
}

// Icono dentro de una "ficha" de color con brillo: la forma de dar color a la interfaz sin saturarla
export function IconBadge({ color, children, size = 44 }: IconBadgeProps) {
  return (
    <Box
      sx={{
        width: size,
        height: size,
        flex: 'none',
        display: 'grid',
        placeItems: 'center',
        borderRadius: '30%',
        color,
        background: `linear-gradient(135deg, ${alpha(color, 0.3)}, ${alpha(color, 0.08)})`,
        border: `1px solid ${alpha(color, 0.45)}`,
        boxShadow: `0 0 24px ${alpha(color, 0.3)}`,
        '& svg': { fontSize: size * 0.55 },
      }}
    >
      {children}
    </Box>
  )
}
