import { z } from 'zod'
import type { Schemas } from '../../shared/api/client'

// Las mismas reglas que CreateDataSourceRequest en la API. Aquí solo sirven para avisar antes, sin viajar;
// la API vuelve a comprobarlas, porque cualquiera puede llamarla sin pasar por este formulario
export const sourceSchema = z.object({
  code: z.string().trim()
    .min(1, 'El código es obligatorio.')
    .max(32, 'El código admite hasta 32 caracteres.')
    .regex(/^[A-Za-z0-9_-]+$/, 'El código solo admite letras, números, guion y guion bajo.'),
  name: z.string().trim()
    .min(3, 'El nombre debe tener entre 3 y 120 caracteres.')
    .max(120, 'El nombre debe tener entre 3 y 120 caracteres.'),
  kind: z.enum(['Sales', 'Billing'], { error: 'Elige el tipo de fuente.' }),
})

export type SourceForm = z.infer<typeof sourceSchema>

// Si la API cambia el contrato y el formulario ya no encaja, esta línea deja de compilar
export const toCreateRequest = (form: SourceForm): Schemas['CreateDataSourceRequest'] => form
