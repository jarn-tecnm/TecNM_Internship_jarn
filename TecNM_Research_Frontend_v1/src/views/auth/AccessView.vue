<script setup>
import { computed, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
const route = useRoute(), router = useRouter(), auth = useAuthStore()
const busy = ref(false), message = ref('')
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
  return reasons[route.query.reason] || 'Ingresa desde el portal institucional para acceder a Investigación.'
})
async function retry() {
  busy.value = true
  await auth.refresh(); busy.value = false
  if (auth.status === 'authenticated') await router.replace('/dashboard')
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
    <p>El inicio de sesión se realiza en LoginControl. Desde el portal selecciona el módulo Investigación.</p>
    <div class="research-actions">
      <button class="tecnm-btn tecnm-btn-primary" :disabled="busy" @click="auth.start(typeof route.query.redirect === 'string' ? route.query.redirect : '/dashboard')">Continuar en LoginControl</button>
      <button class="tecnm-btn tecnm-btn-secondary" :disabled="busy" @click="retry">Comprobar sesión</button>
      <button v-if="auth.user" class="tecnm-btn tecnm-btn-secondary" :disabled="busy" @click="close">Cerrar sesión de Investigación</button>
    </div>
    <p class="research-session-note">Cerrar Investigación no cierra LoginControl ni los demás módulos.</p>
  </section>
</template>
