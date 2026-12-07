import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import apiClient, { resetCsrf } from '../services/api.js'

export const useAuthStore = defineStore('auth', () => {
  const status = ref('unknown'), user = ref(null), session = ref(null), error = ref('')
  let generation = 0, currentRequest = null
  // Retirar las claves conocidas de la implementación heredada; no migrarlas a cookies.
  if (typeof sessionStorage !== 'undefined') {
    sessionStorage.removeItem('authToken'); sessionStorage.removeItem('authUser')
  }
  const isAuthenticated = computed(() => user.value !== null && ['authenticated', 'pending_permissions', 'unavailable'].includes(status.value))
  const roles = computed(() => user.value?.roles || [])
  const permissions = computed(() => user.value?.permissions || [])
  const hasRole = (...values) => values.some(value => roles.value.includes(value))
  const hasPermission = value => permissions.value.includes(value)
  const isAdmin = computed(() => hasRole('administrator'))
  const userDisplayName = computed(() => [user.value?.familyName, user.value?.givenName].filter(Boolean).join(' ') || 'Usuario')
  const profilePath = computed(() => {
    if (user.value?.researcherId) return '/investigadores/' + user.value.researcherId
    if (user.value?.studentId) return '/estudiantes/' + user.value.studentId
    return ''
  })
  const userAvatarInitials = computed(() => userDisplayName.value.split(' ').slice(0, 2).map(x => x[0]).join(''))
  const roleLabel = computed(() => user.value?.roleNames?.join(', ') || (roles.value.length ? 'Roles asignados' : 'Pendiente de permisos'))

  function clear() {
    generation++; currentRequest = null; user.value = null; session.value = null; error.value = ''
    status.value = 'anonymous'; resetCsrf()
  }
  async function refresh() {
    if (currentRequest) return currentRequest
    const version = ++generation
    status.value = 'loading'; error.value = ''
    currentRequest = (async () => {
      try {
        const { data } = await apiClient.get('/v1/session/me', { timeout: 5000 })
        if (version !== generation) return
        if (user.value?.id !== data.user?.id) resetCsrf()
        user.value = data.user; session.value = data.session
        status.value = data.accessStatus === 'pending_permissions' ? 'pending_permissions' : 'authenticated'
      } catch (cause) {
        if (version !== generation) return
        if (cause.response?.status === 401) clear()
        else { status.value = 'unavailable'; error.value = 'No fue posible consultar la sesión. El servicio puede estar temporalmente fuera de línea.' }
      } finally { if (version === generation) currentRequest = null }
    })()
    return currentRequest
  }
  async function loginLocally(username, password) {
    const response = await apiClient.post('/v1/session/local-login', { username, password })
    if (response.status === 202) return true
    clear()
    await refresh()
    return false
  }
  async function verifyAccessCode(code) {
    const response = await apiClient.post('/v1/session/local-login/verify', { code })
    clear()
    await refresh()
    return response.data?.returnPath
  }
  async function logout(all = false) {
    generation++; currentRequest = null
    status.value = user.value ? (roles.value.length ? 'authenticated' : 'pending_permissions') : 'anonymous'
    try {
      await apiClient.post(all ? '/v1/session/logout-all' : '/v1/session/logout')
      clear()
    } catch (cause) {
      error.value = 'No se pudo confirmar el cierre de sesión. Inténtalo nuevamente.'
      throw cause
    }
  }
  function start(returnUrl = '/dashboard') {
    window.location.assign('/api/v1/session/start?returnUrl=' + encodeURIComponent(returnUrl))
  }
  return { status, user, session, error, roles, permissions, isAuthenticated, isAdmin, userDisplayName,
    userAvatarInitials, profilePath, roleLabel, hasRole, hasPermission, refresh, clear, loginLocally, verifyAccessCode, logout, start }
})
