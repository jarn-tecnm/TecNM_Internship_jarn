<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { passwordResetHash, returnAfterLogin } from '@/router'
import ResearchAction from '@/components/common/ResearchAction.vue'
import apiClient from '@/services/api'
const route = useRoute(), router = useRouter(), auth = useAuthStore()
const busy = ref(false), message = ref('')
const username = ref(''), password = ref('')
const code = ref(''), codeRequired = ref(false)
const resetToken = ref(''), newPassword = ref(''), confirmation = ref(''), passwordChanged = ref(false)
const showLocalLogin = computed(() => route.path === '/auth/login' || !auth.user)
const generalVerification = computed(() => route.query.verificar === '1')
const needsCode = computed(() => codeRequired.value || generalVerification.value)
const generalReturnPath = computed(() => {
  const target = returnAfterLogin(route.query.redirect)
  return target.path === '/document-templates' ? target.path : '/dashboard'
})
const reasons = {
  general_unconfigured: 'El portal de Inicio general todavía requiere los datos de conexión del TecNM.',
  general_https_required: 'Para usar Inicio general, abre Investigación en la dirección institucional HTTPS.',
  verification_email_invalid: 'La cuenta requiere un correo válido y único para confirmar el acceso.',
  verification_rate_limited: 'Espera un minuto antes de solicitar otro código.',
  verification_delivery_failed: 'No se pudo enviar el código. Intenta ingresar nuevamente.',
  invalid_request: 'La solicitud de acceso no es válida.', invalid_attempt: 'Este intento venció o ya fue utilizado.',
  access_denied: 'No tienes autorización para ingresar a Investigación desde el portal.',
  provider_unavailable: 'El servicio de acceso no está disponible temporalmente.',
  integration_error: 'No fue posible completar el acceso institucional.',
  local_account_disabled: 'Tu cuenta de Investigación no está habilitada. Contacta a la administración.',
  identity_conflict: 'Se necesita revisar la vinculación de tu cuenta. Contacta a la administración.',
  account_switch_required: 'Hay otra cuenta abierta en Investigación. Cierra esa sesión antes de continuar.',
}
const text = computed(() => {
  if (resetToken.value) return 'Define la contraseña de tu cuenta de Investigación.'
  if (passwordChanged.value) return 'Contraseña guardada. Ya puedes iniciar sesión.'
  if (needsCode.value) return 'Escribe el código de 8 dígitos para confirmar tu acceso.'
  if (typeof route.query.reason === 'string' && Object.hasOwn(reasons, route.query.reason))
    return reasons[route.query.reason]
  return 'Ingresa con tu cuenta de Investigación.'
})
watch(() => route.hash, hash => {
  const match = passwordResetHash.exec(hash)
  if (!match) return
  resetToken.value = match[1]
  codeRequired.value = false
  void router.replace({ path: route.path, query: route.query })
}, { immediate: true })

async function afterLogin(destination = route.query.redirect) {
  if (auth.isAuthenticated && auth.status !== 'unavailable')
    await router.replace(returnAfterLogin(destination).fullPath)
  else if (auth.status !== 'unavailable') message.value = 'No fue posible confirmar la sesión.'
}
async function localLogin() {
  busy.value = true
  message.value = ''
  passwordChanged.value = false
  try {
    if (needsCode.value) {
      const destination = await auth.verifyAccessCode(code.value)
      codeRequired.value = false
      await afterLogin(destination ?? route.query.redirect)
    } else {
      codeRequired.value = await auth.loginLocally(username.value, password.value)
      if (!codeRequired.value) await afterLogin()
    }
  } catch (cause) {
    const status = cause.response?.status
    if (status === 401) message.value = needsCode.value
      ? 'El código es incorrecto, venció o ya fue utilizado.' : 'Usuario o contraseña incorrectos.'
    else if (status === 429) message.value = 'Espera un minuto antes de volver a intentarlo.'
    else if (status === 503) message.value = 'No fue posible confirmar el acceso. Revisa la disponibilidad del servicio de correo y del servidor.'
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

async function returnToLogin() {
  codeRequired.value = false
  message.value = ''
  if (generalVerification.value) await router.replace('/auth/login')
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
      <ResearchAction icon="confirm" label="Guardar contraseña" show-label class="tecnm-btn tecnm-btn-primary" type="submit" :busy="busy" :disabled="busy" />
    </form>
    <form v-else-if="showLocalLogin" class="tecnm-form-stack" @submit.prevent="localLogin">
      <template v-if="!needsCode">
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
        <ResearchAction :icon="needsCode ? 'confirm' : 'login'" :label="needsCode ? 'Verificar código' : 'Ingresar'"
          show-label class="tecnm-btn tecnm-btn-primary" type="submit" :busy="busy" :disabled="busy" />
        <ResearchAction v-if="needsCode" icon="back" label="Volver al ingreso"
          class="tecnm-btn tecnm-btn-secondary" :disabled="busy" @click="returnToLogin" />
      </div>
    </form>
    <div v-if="!resetToken && !needsCode" class="research-actions">
      <ResearchAction icon="open" label="Inicio general" show-label class="tecnm-btn tecnm-btn-secondary"
        :disabled="busy" @click="auth.start(generalReturnPath)" />
      <ResearchAction v-if="auth.user" icon="logout" label="Cerrar sesión de Investigación"
        class="tecnm-btn tecnm-btn-secondary" :disabled="busy" @click="close" />
    </div>
  </section>
</template>
