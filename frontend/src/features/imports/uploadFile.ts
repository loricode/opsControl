import { toApiError, unreachable, type ApiPaths } from '../../shared/api/client'

// El tipo de la respuesta sale del contrato: el 202 de POST /api/imports
export type UploadedBatch = ApiPaths['/api/imports']['post']['responses'][202]['content']['application/json']

// Las mismas reglas que ImportService. Repetirlas aquí ahorra subir 20 MB para que el servidor diga que no
export const ACCEPTED_EXTENSIONS = ['.csv', '.xlsx']
export const MAX_FILE_BYTES = 20 * 1024 * 1024

/** Null si el archivo se puede subir; si no, por qué. */
export function checkFile(file: File): string | null {
  const extension = file.name.slice(file.name.lastIndexOf('.')).toLowerCase()
  if (!ACCEPTED_EXTENSIONS.includes(extension)) return `Solo se aceptan archivos ${ACCEPTED_EXTENSIONS.join(' y ')}.`
  if (file.size === 0) return 'El archivo está vacío.'
  if (file.size > MAX_FILE_BYTES) return 'El archivo supera el límite de 20 MB.'
  return null
}

interface UploadOptions {
  dataSourceId: string
  file: File
  /** De 0 a 1: cuánto del archivo ya salió del navegador. */
  onProgress: (fraction: number) => void
}

/**
 * fetch no informa del progreso de subida; XMLHttpRequest sí. Por eso esta llamada no usa el cliente generado,
 * pero responde igual que él: el lote, o un ApiError.
 */
export function uploadFile({ dataSourceId, file, onProgress }: UploadOptions): Promise<UploadedBatch> {
  return new Promise((resolve, reject) => {
    const request = new XMLHttpRequest()
    request.open('POST', '/api/imports')
    request.upload.onprogress = (event) => { if (event.lengthComputable) onProgress(event.loaded / event.total) }
    request.onerror = () => reject(unreachable())
    request.onload = () => {
      let body: unknown
      try { body = JSON.parse(request.responseText) } catch { body = undefined }
      if (request.status === 202) resolve(body as UploadedBatch)
      else reject(toApiError(request.status, body))
    }

    const form = new FormData()
    form.append('dataSourceId', dataSourceId)
    form.append('file', file)
    request.send(form) // sin Content-Type a mano: el navegador escribe el boundary del multipart
  })
}
