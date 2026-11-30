<script setup>
import { ref } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { useConfirm } from '@/composables/useConfirm'
const auth = useAuthStore(), { confirm } = useConfirm()
const error = ref(''), busy = ref(false)
async function closeAll() {
  if (!await confirm({ title: 'Cerrar sesiones de Investigación', message: 'Se cerrarán tus sesiones de este módulo en todos los dispositivos. LoginControl y los otros módulos permanecerán abiertos.' })) return
  busy.value = true
  try { await auth.logout(true); window.location.assign('/auth/login') }
  catch { error.value = auth.error }
  finally { busy.value = false }
}
</script>
<template>
  <section class="tecnm-card research-access">
    <h1>Investigación · TecNM Monclova</h1>
    <p>Bienvenido, {{ auth.userDisplayName }}.</p>
    <p>Tu identidad institucional fue verificada. Las operaciones disponibles dependen de tus permisos locales.</p>
    <p v-if="error" class="tecnm-alert tecnm-alert-danger" role="alert">{{ error }}</p>
    <p>Roles: {{ auth.roleLabel }}</p>
    <p v-if="auth.session">Vencimiento absoluto: {{ new Date(auth.session.expiresAt).toLocaleString('es-MX') }}</p>
    <div class="research-actions">
      <router-link v-if="auth.isAdmin" class="tecnm-btn tecnm-btn-primary" to="/document-templates">Consultar plantillas</router-link>
      <button class="tecnm-btn tecnm-btn-secondary" :disabled="busy" @click="closeAll">Cerrar mis sesiones de Investigación</button>
    </div>
  </section>
</template>
