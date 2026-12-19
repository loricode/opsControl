import { zodResolver } from '@hookform/resolvers/zod'
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField } from '@mui/material'
import { Controller, useForm, type Control, type FieldPath } from 'react-hook-form'
import { ApiError } from '../../shared/api/client'
import { sourceSchema, type SourceForm } from './sourceForm'
import { useCreateSource } from './sourcesApi'

const empty: SourceForm = { code: '', name: '', kind: 'Sales' }

// Controller conecta un campo de MUI con el formulario. Ojo con la ref: va al <input> (inputRef), no a la caja que lo envuelve
function Field({ control, name, label, helper, select, children }: {
  control: Control<SourceForm>; name: FieldPath<SourceForm>; label: string; helper?: string; select?: boolean; children?: React.ReactNode
}) {
  return (
    <Controller control={control} name={name} render={({ field: { ref, ...field }, fieldState }) => (
      <TextField
        {...field} inputRef={ref} label={label} select={select} fullWidth
        error={!!fieldState.error} helperText={fieldState.error?.message ?? helper}
      >
        {children}
      </TextField>
    )} />
  )
}

export function CreateSourceDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const createSource = useCreateSource()
  const { control, handleSubmit, setError, reset, formState: { errors, isSubmitting } } = useForm<SourceForm>({
    resolver: zodResolver(sourceSchema),
    defaultValues: empty,
  })

  const close = () => { reset(empty); onClose() }

  const submit = handleSubmit(async (form) => {
    try {
      await createSource.mutateAsync(form)
      close()
    } catch (error) {
      // Lo que solo sabe el servidor también se muestra junto al campo, no en un aviso genérico
      if (!(error instanceof ApiError)) throw error
      if (error.status === 409) return setError('code', { message: error.message }, { shouldFocus: true })
      const fields = Object.entries(error.fieldErrors).filter(([name]) => name in empty)
      if (fields.length === 0) return setError('root', { message: `${error.title} ${error.message}` })
      for (const [name, messages] of fields) setError(name as FieldPath<SourceForm>, { message: messages[0] })
    }
  })

  return (
    <Dialog open={open} onClose={close} fullWidth maxWidth="sm">
      <DialogTitle>Nueva fuente de datos</DialogTitle>
      <DialogContent>
        {/* noValidate: los mensajes los pone Zod, en español y con el mismo estilo; no el navegador */}
        <Box component="form" id="source-form" onSubmit={submit} noValidate>
        <Stack spacing={2.5} sx={{ pt: 1 }}>
          {errors.root && <Alert severity="error" variant="outlined">{errors.root.message}</Alert>}
          <Field control={control} name="code" label="Código" helper="Letras, números, guion y guion bajo. Se guarda en mayúsculas." />
          <Field control={control} name="name" label="Nombre" />
          <Field control={control} name="kind" label="Tipo" select>
            <MenuItem value="Sales">Ventas</MenuItem>
            <MenuItem value="Billing">Facturación</MenuItem>
          </Field>
        </Stack>
        </Box>
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2.5 }}>
        <Button onClick={close}>Cancelar</Button>
        <Button type="submit" form="source-form" variant="contained" loading={isSubmitting}>Crear fuente</Button>
      </DialogActions>
    </Dialog>
  )
}
