import axios from 'axios'

export const apiClient = axios.create({ baseURL: '/api', withCredentials: true })
let csrfToken = null
let csrfRequest = null
let csrfVersion = 0

export function resetCsrf() { csrfVersion++; csrfToken = null; csrfRequest = null }
async function getCsrf() {
  if (csrfToken) return csrfToken
  if (!csrfRequest) {
    const version = csrfVersion
    csrfRequest = apiClient.get('/v1/session/csrf').then(({ data }) => {
      if (version !== csrfVersion) throw new Error('La sesión cambió. Repite la operación.')
      csrfToken = data.requestToken
      return csrfToken
    }).finally(() => { if (version === csrfVersion) csrfRequest = null })
  }
  return csrfRequest
}
apiClient.interceptors.request.use(async config => {
  // La identidad viaja únicamente en la cookie HttpOnly del servidor.
  config.headers.delete('Authorization')
  if (config.data instanceof FormData) config.headers.delete('Content-Type')
  if (!['get', 'head', 'options'].includes((config.method || 'get').toLowerCase()))
    config.headers.set('X-CSRF-TOKEN', await getCsrf())
  return config
})
apiClient.interceptors.response.use(response => response, error => {
  const url = error.config?.url || ''
  if (error.response?.status === 401 && !url.includes('/session/')) {
    resetCsrf()
    if (typeof window !== 'undefined') window.dispatchEvent(new Event('research:unauthorized'))
  }
  if (error.response?.data?.code === 'csrf_invalid') resetCsrf()
  // Ningún POST se repite automáticamente: su resultado podría ser ambiguo.
  return Promise.reject(error)
})
export function getUploadErrorMessage(error, action = 'subir el archivo') {
  const messages = { 401: 'La sesión venció.', 403: 'No tienes permiso para esta operación.',
    404: 'El archivo no está disponible.', 413: 'El archivo supera el tamaño permitido.',
    415: 'Formato de archivo no permitido.', 503: 'El servicio no está disponible temporalmente.' }
  return messages[error?.response?.status] || `No se pudo ${action}. Revisa los datos e inténtalo nuevamente.`
}
export default apiClient
