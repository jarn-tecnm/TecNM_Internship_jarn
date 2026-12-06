<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { allows } from '@/features/research/shared/resources'
import apiClient from '@/services/api'
const route = useRoute(), router = useRouter(), auth = useAuthStore()
const busy = ref(false), message = ref('')
const options = ref(null), optionsLoading = ref(true)
const username = ref(''), password = ref('')
const code = ref(''), codeRequired = ref(false)
const resetToken = ref(''), newPassword = ref(''), confirmation = ref(''), passwordChanged = ref(false)
const showLocalLogin = computed(() => route.path === '/auth/login' && options.value?.localLoginEnabled &&
  !auth.user && !resetToken.value)
const showTestLogin = computed(() => route.path === '/auth/login' && options.value?.testLoginEnabled && !auth.user)
const reasons = {
  invalid_request: 'La solicitud de acceso no es válida.', invalid_attempt: 'Este intento venció o ya fue utilizado.',
  access_denied: 'No tienes autorización para ingresar a Investigación desde el portal.',
  provider_unavailable: 'El servicio de acceso no está disponible temporalmente.',
  integration_error: 'No fue posible completar el acceso institucional.',
  local_account_disabled: 'Tu cuenta de Investigación no está habilitada. Contacta a la administración.',
  identity_conflict: 'Se necesita revisar la vinculación de tu cuenta. Contacta a la administración.',
  account_switch_required: 'Hay otra cuenta abierta en Investigación. Cierra esa sesión antes de continuar.',
}
const text = computed(() => {
  if (route.path === '/auth/pending') return 'Tu identidad fue verificada. Falta asignar tus permisos en Investigación.'
  if (route.path === '/forbidden') return 'Tu sesión es válida, pero no tienes permiso para esta sección.'
  if (auth.status === 'unavailable') return auth.error
  if (typeof route.query.reason === 'string' && Object.hasOwn(reasons, route.query.reason))
    return reasons[route.query.reason]
  if (optionsLoading.value) return 'Consultando opciones de acceso…'
  if (resetToken.value) return 'Define la contraseña de tu cuenta de Investigación.'
  if (passwordChanged.value) return 'Contraseña guardada. Ya puedes iniciar sesión.'
  if (codeRequired.value) return 'Escribe el código de 8 dígitos que enviamos al correo de tu cuenta.'
  if (options.value?.localLoginEnabled) return 'Ingresa con tu cuenta de Investigación.'
  if (options.value?.loginControlEnabled) return 'Ingresa desde el portal institucional para acceder a Investigación.'
  if (options.value?.testLoginEnabled) return 'Ingresa con tu usuario y contraseña de pruebas.'
  return 'El inicio de sesión no está disponible.'
})
async function loadOptions() {
  optionsLoading.value = true
  try { options.value = (await apiClient.get('/v1/session/options')).data }
  catch { options.value = null }
  finally { optionsLoading.value = false }
}
onMounted(loadOptions)
watch(() => route.hash, hash => {
  const match = /^#restablecer=([0-9a-f]{32}\.[0-9a-f]{64})$/i.exec(hash)
  if (!match) return
  resetToken.value = match[1]
  codeRequired.value = false
  void router.replace({ path: route.path, query: route.query })
}, { immediate: true })

function returnPath() {
  const redirect = route.query.redirect
  if (typeof redirect !== 'string' || !redirect.startsWith('/') || redirect.startsWith('//') || redirect.includes('\\'))
    return '/dashboard'
  const resolved = router.resolve(redirect)
  return resolved.meta.requiresAuth && allows(auth, resolved.meta.researchAccess) &&
    !['/auth/pending', '/forbidden'].includes(resolved.path)
    ? resolved.fullPath : '/dashboard'
}

async function afterLogin() {
  if (auth.status === 'authenticated') await router.replace(returnPath())
  else if (auth.status === 'pending_permissions') await router.replace('/auth/pending')
  else message.value = auth.error || 'No fue posible confirmar la sesión. Usa Comprobar sesión.'
}
async function localLogin() {
  busy.value = true
  message.value = ''
  passwordChanged.value = false
  try {
    if (codeRequired.value) {
      await auth.verifyLocalCode(code.value)
      codeRequired.value = false
      await afterLogin()
    } else {
      codeRequired.value = await auth.loginLocally(username.value, password.value)
      if (!codeRequired.value) await afterLogin()
    }
  } catch (cause) {
    const status = cause.response?.status
    if (status === 401) message.value = codeRequired.value
      ? 'El código es incorrecto, venció o ya fue utilizado.' : 'Usuario o contraseña incorrectos.'
    else if (status === 429) message.value = 'Espera un minuto antes de volver a intentarlo.'
    else if (cause.response?.data?.code === 'account_switch_required') message.value = reasons.account_switch_required
    else message.value = 'No se pudo completar el acceso. Inténtalo nuevamente.'
  } finally {
    busy.value = false
    password.value = ''
    code.value = ''
  }
}
async function setPassword() {
  message.value = ''
  if (newPassword.value !== confirmation.value) {
    message.value = 'Las contraseñas no coinciden.'
    return
  }
  busy.value = true
  try {
    await apiClient.post('/v1/session/local-password', { token: resetToken.value, password: newPassword.value })
    resetToken.value = ''
    passwordChanged.value = true
    await auth.refresh()
  } catch (cause) {
    const status = cause.response?.status
    if (status === 401) message.value = 'El enlace venció, es incorrecto o ya fue utilizado.'
    else if (status === 400) message.value = 'Usa una contraseña nueva de al menos 15 caracteres.'
    else message.value = 'No se pudo guardar la contraseña. Inténtalo nuevamente.'
  } finally {
    newPassword.value = ''
    confirmation.value = ''
    busy.value = false
  }
}

async function testLogin() {
  busy.value = true
  message.value = ''
  try {
    await auth.loginForTesting(username.value, password.value)
    await afterLogin()
  } catch (cause) {
    const status = cause.response?.status
    if (status === 401) message.value = 'Usuario o contraseña incorrectos.'
    else if (cause.response?.data?.code === 'local_account_disabled') message.value = reasons.local_account_disabled
    else if (status === 429) message.value = 'Demasiados intentos. Inténtalo de nuevo en un minuto.'
    else if (cause.response?.data?.code === 'account_switch_required')
      message.value = 'Cierra la sesión actual antes de cambiar de cuenta.'
    else message.value = 'No fue posible iniciar la sesión de pruebas. Inténtalo nuevamente.'
  } finally {
    password.value = ''
    busy.value = false
  }
}

async function retry() {
  busy.value = true
  await Promise.all([auth.refresh(), loadOptions()]); busy.value = false
  if (auth.status === 'authenticated') await router.replace(returnPath())
  else if (auth.status === 'pending_permissions') await router.replace('/auth/pending')
}
async function close() {
  busy.value = true; message.value = ''
  try { await auth.logout(); await router.replace('/auth/login') }
  catch { message.value = auth.error }
  finally { busy.value = false }
}
</script>
<template>
  <section class="tecnm-card research-access" aria-labelledby="access-title">
    <h1 id="access-title">Acceso a Investigación</h1>
    <p role="status">{{ text }}</p>
    <p v-if="message" class="tecnm-alert tecnm-alert-danger" role="alert">{{ message }}</p>
    <form v-if="resetToken" class="tecnm-form-stack" @submit.prevent="setPassword">
      <div class="tecnm-form-group">
        <label for="research-new-password">Nueva contraseña</label>
        <input id="research-new-password" v-model="newPassword" class="tecnm-form-control" type="password"
          autocomplete="new-password" maxlength="256" :disabled="busy" required>
      </div>
      <div class="tecnm-form-group">
        <label for="research-confirm-password">Confirmar contraseña</label>
        <input id="research-confirm-password" v-model="confirmation" class="tecnm-form-control" type="password"
          autocomplete="new-password" maxlength="256" :disabled="busy" required>
      </div>
      <button class="tecnm-btn tecnm-btn-primary" type="submit" :disabled="busy">Guardar contraseña</button>
    </form>
    <form v-else-if="showLocalLogin" class="tecnm-form-stack" @submit.prevent="localLogin">
      <template v-if="!codeRequired">
        <div class="tecnm-form-group">
          <label for="research-local-email">Correo</label>
          <input id="research-local-email" v-model="username" class="tecnm-form-control"
            type="email" autocomplete="username" maxlength="320" :disabled="busy" required>
        </div>
        <div class="tecnm-form-group">
          <label for="research-local-password">Contraseña</label>
          <input id="research-local-password" v-model="password" class="tecnm-form-control"
            type="password" autocomplete="current-password" maxlength="256" :disabled="busy" required>
        </div>
      </template>
      <div v-else class="tecnm-form-group">
        <label for="research-local-code">Código por correo</label>
        <input id="research-local-code" v-model="code" class="tecnm-form-control" type="text"
          inputmode="numeric" autocomplete="one-time-code" pattern="[0-9]{8}" maxlength="8" :disabled="busy" required>
      </div>
      <div class="research-actions">
        <button class="tecnm-btn tecnm-btn-primary" type="submit" :disabled="busy">{{ codeRequired ? 'Verificar código' : 'Ingresar' }}</button>
        <button v-if="codeRequired" class="tecnm-btn tecnm-btn-secondary" type="button" :disabled="busy"
          @click="codeRequired = false; message = ''">Volver al ingreso</button>
      </div>
    </form>
    <form v-else-if="showTestLogin" class="tecnm-form-stack" @submit.prevent="testLogin">
      <div class="tecnm-form-group">
        <label for="research-test-username">{{ options?.testUserAccountsEnabled ? 'Usuario o correo' : 'Usuario' }}</label>
        <input id="research-test-username" v-model="username" class="tecnm-form-control"
          autocomplete="username" maxlength="320" :disabled="busy" required>
      </div>
      <div class="tecnm-form-group">
        <label for="research-test-password">Contraseña</label>
        <input id="research-test-password" v-model="password" class="tecnm-form-control"
          type="password" autocomplete="current-password" maxlength="256" :disabled="busy" required>
      </div>
      <div class="research-actions">
        <button class="tecnm-btn tecnm-btn-primary" type="submit" :disabled="busy">Ingresar para pruebas</button>
      </div>
    </form>
    <p v-if="options?.loginControlEnabled">Desde el portal institucional selecciona el módulo Investigación.</p>
    <div class="research-actions">
      <button v-if="options?.loginControlEnabled" class="tecnm-btn tecnm-btn-primary" :disabled="busy" @click="auth.start(typeof route.query.redirect === 'string' ? route.query.redirect : '/dashboard')">Continuar en LoginControl</button>
      <button class="tecnm-btn tecnm-btn-secondary" :disabled="busy" @click="retry">Comprobar sesión</button>
      <button v-if="auth.user" class="tecnm-btn tecnm-btn-secondary" :disabled="busy" @click="close">Cerrar sesión de Investigación</button>
    </div>
    <p v-if="options?.loginControlEnabled" class="research-session-note">Cerrar Investigación no cierra LoginControl ni los demás módulos.</p>
  </section>
</template>
