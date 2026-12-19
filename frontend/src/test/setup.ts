import '@testing-library/jest-dom/vitest'
import { cleanup, configure } from '@testing-library/react'
import { afterEach, vi } from 'vitest'

// Las pantallas se cargan diferidas: la primera prueba de cada archivo compila su módulo al vuelo y, con
// varios archivos en paralelo, eso pasa del segundo que espera Testing Library por defecto
configure({ asyncUtilTimeout: 5000 })

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})
