import { alpha, createTheme } from '@mui/material/styles'
import '@fontsource/inter/400.css'
import '@fontsource/inter/500.css'
import '@fontsource/inter/600.css'
import '@fontsource/inter/800.css'

// Identidad visual de OpsControl: fondo negro, superficies de vidrio y acentos de color.
// Todo el estilo vive aquí para que cada pantalla nueva herede el mismo aspecto sin repetir CSS.
export const acentos = {
  violeta: '#8B5CF6',
  azul: '#3B82F6',
  cian: '#22D3EE',
  verde: '#34D399',
  ambar: '#F59E0B',
  rosa: '#F472B6',
  rojo: '#F87171',
} as const

// Superficie de vidrio: translúcida, con desenfoque del fondo y un borde de luz
export const vidrio = {
  backgroundColor: alpha('#FFFFFF', 0.04),
  backgroundImage: `linear-gradient(135deg, ${alpha('#FFFFFF', 0.08)} 0%, ${alpha('#FFFFFF', 0.015)} 100%)`,
  backdropFilter: 'blur(18px) saturate(140%)',
  border: `1px solid ${alpha('#FFFFFF', 0.1)}`,
  boxShadow: `inset 0 1px 0 ${alpha('#FFFFFF', 0.08)}, 0 20px 50px ${alpha('#000000', 0.45)}`,
} as const

const degradado = (a: string, b: string) => `linear-gradient(135deg, ${a} 0%, ${b} 100%)`

export const theme = createTheme({
  cssVariables: true,
  palette: {
    mode: 'dark',
    primary: { main: acentos.violeta },
    secondary: { main: acentos.cian },
    success: { main: acentos.verde },
    warning: { main: acentos.ambar },
    error: { main: acentos.rojo },
    info: { main: acentos.azul },
    background: { default: '#05060A', paper: '#0B0D14' },
    text: { primary: '#ECEFF7', secondary: '#9AA3B8' },
    divider: alpha('#FFFFFF', 0.08),
  },
  typography: {
    fontFamily: '"Inter", system-ui, sans-serif',
    h1: { fontWeight: 800, letterSpacing: '-0.03em' },
    h2: { fontWeight: 800, letterSpacing: '-0.02em' },
    h6: { fontWeight: 600 },
    button: { fontWeight: 600, textTransform: 'none' },
  },
  shape: { borderRadius: 14 },
  components: {
    MuiCssBaseline: {
      styleOverrides: {
        body: {
          minHeight: '100vh',
          // Halos de color fijos detrás del vidrio: dan profundidad sin distraer
          background: `
            radial-gradient(900px 600px at 10% -10%, ${alpha(acentos.violeta, 0.22)}, transparent 60%),
            radial-gradient(800px 600px at 100% 0%, ${alpha(acentos.cian, 0.14)}, transparent 60%),
            radial-gradient(900px 700px at 50% 110%, ${alpha(acentos.azul, 0.16)}, transparent 60%),
            #05060A`,
          backgroundAttachment: 'fixed',
        },
      },
    },
    MuiPaper: {
      styleOverrides: { root: { backgroundImage: 'none' } },
    },
    MuiCard: {
      defaultProps: { elevation: 0 },
      styleOverrides: { root: { ...vidrio, borderRadius: 20 } },
    },
    MuiAppBar: {
      defaultProps: { elevation: 0, color: 'transparent' },
      styleOverrides: { root: { ...vidrio, boxShadow: 'none', borderWidth: '0 0 1px 0', borderRadius: 0 } },
    },
    MuiButton: {
      styleOverrides: {
        root: {
          borderRadius: 12,
          paddingInline: 18,
          // MUI 9: los estilos por combinación de props se declaran como variants
          variants: [
            {
              props: { variant: 'contained', color: 'primary' },
              style: {
                background: degradado(acentos.violeta, acentos.azul),
                boxShadow: `0 8px 24px ${alpha(acentos.violeta, 0.35)}`,
                '&:hover': { boxShadow: `0 10px 30px ${alpha(acentos.violeta, 0.55)}` },
              },
            },
            {
              props: { variant: 'contained', color: 'secondary' },
              style: {
                background: degradado(acentos.cian, acentos.azul),
                color: '#05060A',
                boxShadow: `0 8px 24px ${alpha(acentos.cian, 0.3)}`,
              },
            },
            { props: { variant: 'outlined' }, style: { ...vidrio, boxShadow: 'none' } },
          ],
        },
      },
    },
    MuiChip: {
      styleOverrides: {
        root: { fontWeight: 600, backdropFilter: 'blur(8px)' },
        colorSuccess: { backgroundColor: alpha(acentos.verde, 0.15), color: acentos.verde, border: `1px solid ${alpha(acentos.verde, 0.4)}` },
        colorError: { backgroundColor: alpha(acentos.rojo, 0.15), color: acentos.rojo, border: `1px solid ${alpha(acentos.rojo, 0.4)}` },
        colorDefault: { backgroundColor: alpha('#FFFFFF', 0.06), border: `1px solid ${alpha('#FFFFFF', 0.12)}` },
      },
    },
  },
})
