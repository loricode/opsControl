import { expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/client'
import { stubUpload } from '../../test/renderApp'
import { checkFile, MAX_FILE_BYTES, uploadFile } from './uploadFile'

const file = (name: string, size = 10) => new File([new Uint8Array(size)], name)

it('rechaza en el navegador lo que el servidor también rechazaría', () => {
  expect(checkFile(file('ventas.pdf'))).toBe('Solo se aceptan archivos .csv y .xlsx.')
  expect(checkFile(file('ventas.csv', 0))).toBe('El archivo está vacío.')
  expect(checkFile(file('ventas.xlsx', MAX_FILE_BYTES + 1))).toBe('El archivo supera el límite de 20 MB.')
  expect(checkFile(file('VENTAS.CSV'))).toBeNull()
})

it('informa del progreso y devuelve el lote del 202', async () => {
  const sent = stubUpload({ status: 202, body: { id: 'b1', status: 'Pending' } })
  const onProgress = vi.fn()

  const batch = await uploadFile({ dataSourceId: 's1', file: file('ventas.csv'), onProgress })

  expect(batch).toMatchObject({ id: 'b1', status: 'Pending' })
  expect(onProgress).toHaveBeenCalledWith(0.5)
  expect(sent[0].get('dataSourceId')).toBe('s1')
})

it('un rechazo del servidor llega como ApiError, con su mensaje', async () => {
  stubUpload({ status: 409, body: { title: 'Conflicto', detail: 'La fuente VENTAS_WEB está desactivada y no recibe archivos.', status: 409 } })

  const upload = uploadFile({ dataSourceId: 's1', file: file('ventas.csv'), onProgress: () => {} })

  await expect(upload).rejects.toBeInstanceOf(ApiError)
  await expect(upload).rejects.toThrow('La fuente VENTAS_WEB está desactivada y no recibe archivos.')
})
