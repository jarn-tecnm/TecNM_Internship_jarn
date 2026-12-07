import api from '@/services/api'

export const pageSize = 20
export const read = async (path, params, signal) => (await api.get('/v1' + path, { params, signal })).data
export const write = async (method, path, data, signal) => (await api.request({ method, url: '/v1' + path, data, signal })).data
export const emptyPage = () => ({ items: [], totalPages: 0, totalCount: 0 })
export const isCanceled = error => error?.code === 'ERR_CANCELED'
export const uncertain = error => !error?.response || error.response.status >= 500

export function errorMessage(error) {
  const response = error?.response
  const messages = {
    400: 'Revisa los datos de la solicitud.', 401: 'Tu sesión venció.', 403: 'No tienes acceso a esta operación.',
    404: 'El recurso no está disponible.', 409: 'La operación entra en conflicto con el estado actual.',
    413: 'El archivo supera el límite de 30 MiB.', 415: 'El formato del archivo no está permitido.',
    429: 'Demasiadas solicitudes. Espera un momento antes de volver a intentar.',
  }
  if (!response) return 'No fue posible comunicarse con Investigación.'
  if (response.status >= 500) return 'El servicio no está disponible temporalmente.'
  if (response.data?.errors) return messages[400]
  return response.data?.title || messages[response.status] || 'No fue posible completar la operación.'
}

export function fieldErrors(error) {
  const errors = error?.response?.data?.errors || {}
  return Object.fromEntries(Object.entries(errors).map(([key, value]) => [
    key.replace(/^\$\./, '').toLowerCase(), (Array.isArray(value) ? value : [value]).map(validationMessage).join(' '),
  ]))
}

function validationMessage(message) {
  const text = String(message)
  if (text.includes('field is required')) return 'Este campo es obligatorio.'
  if (text.includes('valid e-mail address')) return 'Ingresa un correo electrónico válido.'
  if (/must be|could not be converted|not valid|is invalid|JSON/.test(text)) return 'Revisa el formato y el valor de este campo.'
  return text
}

export async function download(path, fallback, params, signal) {
  const response = await api.get('/v1' + path, { params, signal, responseType: 'blob' })
  const disposition = response.headers['content-disposition'] || ''
  const encoded = disposition.match(/filename\*=UTF-8''([^;]+)/i)?.[1]
  let name = disposition.match(/filename="?([^";]+)"?/i)?.[1] || fallback
  if (encoded) {
    try { name = decodeURIComponent(encoded) } catch { /* Conservar el nombre ordinario. */ }
  }
  const url = URL.createObjectURL(response.data)
  const link = document.createElement('a')
  link.href = url
  link.download = (name || 'descarga').split(/[\\/]/).pop().replace(/[\u0000-\u001f]/g, '')
  document.body.append(link)
  link.click()
  link.remove()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}

export const documentTypes = '.pdf,.png,.jpg,.jpeg,.docx,.xlsx'

export function fileError(file) {
  if (!file) return 'Selecciona un archivo.'
  if (file.size > 30 * 1024 * 1024) return 'El archivo supera el límite de 30 MiB.'
  if (!documentTypes.split(',').some(extension => file.name.toLowerCase().endsWith(extension)))
    return 'Selecciona un archivo PDF, PNG, JPG, DOCX o XLSX.'
  return ''
}

export async function uploadDocument(documentTypeId, file, signal) {
  const form = new FormData()
  form.set('documentTypeId', documentTypeId)
  form.set('file', file)
  return write('post', '/documents', form, signal)
}
