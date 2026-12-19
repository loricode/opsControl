import UploadIcon from '@mui/icons-material/CloudUpload'
import { Alert, Box, Button, Card, CardContent, LinearProgress, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { alpha } from '@mui/material/styles'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type DragEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { acentos } from '../../app/theme'
import { ErrorNotice } from '../../shared/ui/ErrorNotice'
import { sourcesQuery } from '../sources/sourcesApi'
import { importQuery } from './importsApi'
import { ACCEPTED_EXTENSIONS, checkFile, uploadFile } from './uploadFile'

export function UploadPanel() {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const sources = useQuery(sourcesQuery)
  const active = sources.data?.filter((source) => source.isActive) ?? []

  const [sourceId, setSourceId] = useState('')
  const [dragging, setDragging] = useState(false)
  const [rejection, setRejection] = useState<string | null>(null)
  const [progress, setProgress] = useState(0)

  const upload = useMutation({
    mutationFn: (file: File) => uploadFile({ dataSourceId: sourceId, file, onProgress: setProgress }),
    onSuccess: (batch) => {
      // El 202 ya trae el lote: se guarda en la caché y su pantalla abre sin esperar otra petición
      queryClient.setQueryData(importQuery(batch.id).queryKey, batch)
      void queryClient.invalidateQueries({ queryKey: ['imports', 'list'] })
      void navigate(`/importaciones/${batch.id}`)
    },
  })

  const send = (file: File | undefined) => {
    if (!file) return
    const problem = checkFile(file)
    setRejection(problem)
    if (problem) return
    setProgress(0)
    upload.mutate(file)
  }

  const onDrop = (event: DragEvent) => {
    event.preventDefault() // sin esto, el navegador abre el archivo en lugar de dárnoslo
    setDragging(false)
    if (sourceId) send(event.dataTransfer.files[0])
  }

  if (sources.isSuccess && active.length === 0)
    return <Alert severity="info" variant="outlined">No hay fuentes activas que reciban archivos. <Link to="/fuentes">Crea o activa una</Link> primero.</Alert>

  return (
    <Card sx={{ mb: 4 }}>
      <CardContent sx={{ p: { xs: 2.5, md: 3.5 } }}>
        <Stack spacing={2.5}>
          <TextField select label="Fuente de datos" value={sourceId} onChange={(event) => setSourceId(event.target.value)} sx={{ maxWidth: 420 }}>
            {active.map((source) => <MenuItem key={source.id} value={source.id}>{source.name} · {source.code}</MenuItem>)}
          </TextField>

          <Box
            onDragOver={(event) => { event.preventDefault(); setDragging(true) }}
            onDragLeave={() => setDragging(false)}
            onDrop={onDrop}
            sx={{
              p: 4, borderRadius: '20px', textAlign: 'center', border: '2px dashed',
              borderColor: dragging ? acentos.cian : alpha('#FFFFFF', 0.18),
              backgroundColor: dragging ? alpha(acentos.cian, 0.08) : 'transparent',
              opacity: sourceId ? 1 : 0.5, transition: 'all .2s',
            }}
          >
            <UploadIcon sx={{ fontSize: 44, color: acentos.cian }} />
            <Typography sx={{ fontWeight: 600, mt: 1 }}>Arrastra aquí un archivo {ACCEPTED_EXTENSIONS.join(' o ')}</Typography>
            <Typography variant="body2" sx={{ color: 'text.secondary', mb: 2 }}>Hasta 20 MB. Se procesa en segundo plano: no hace falta esperar en esta pantalla.</Typography>
            {/* El botón es un <label> del input: funciona con teclado y con lector de pantalla, sin trucos */}
            <Button component="label" variant="outlined" color="secondary" disabled={!sourceId || upload.isPending}>
              Elegir archivo
              <input type="file" hidden accept={ACCEPTED_EXTENSIONS.join(',')} onChange={(event) => { send(event.target.files?.[0]); event.target.value = '' }} />
            </Button>
          </Box>

          {upload.isPending && (
            <Box role="status" aria-label="Subiendo archivo">
              <LinearProgress variant="determinate" value={progress * 100} sx={{ height: 8, borderRadius: 4 }} />
              <Typography variant="caption" sx={{ color: 'text.secondary' }}>Subiendo… {Math.round(progress * 100)} %</Typography>
            </Box>
          )}
          {rejection && <Alert severity="warning" variant="outlined">{rejection}</Alert>}
          {upload.isError && <ErrorNotice error={upload.error} onRetry={() => upload.reset()} />}
        </Stack>
      </CardContent>
    </Card>
  )
}
