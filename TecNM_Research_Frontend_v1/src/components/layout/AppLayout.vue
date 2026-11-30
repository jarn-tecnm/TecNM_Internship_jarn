<script setup>
import { onMounted, onUnmounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import AppHeader from '@/components/layout/AppHeader.vue'
import AppFooter from '@/components/layout/AppFooter.vue'
import ConfirmModal from '@/components/common/ConfirmModal.vue'
const route = useRoute(), router = useRouter(), auth = useAuthStore()
const expired = ref(false)
let timer
async function check() {
  if (document.visibilityState !== 'visible') return
  await auth.refresh()
  clearTimeout(timer)
  if (auth.session) {
    const remaining = Math.min(Date.parse(auth.session.expiresAt), Date.parse(auth.session.idleExpiresAt)) - Date.now()
    // Consultar al vencer la estimación: otras peticiones pueden haber renovado la actividad.
    if (remaining > 0) timer = setTimeout(check, remaining + 100)
  }
  if (auth.status === 'anonymous' && route.meta.requiresAuth) await unauthorized()
}
async function unauthorized() {
  clearTimeout(timer); auth.clear(); expired.value = true
  if (route.path !== '/auth/login') await router.replace({ path: '/auth/login', query: { redirect: route.fullPath } })
}
onMounted(() => {
  document.addEventListener('visibilitychange', check)
  window.addEventListener('research:unauthorized', unauthorized)
  void check()
})
onUnmounted(() => { clearTimeout(timer); document.removeEventListener('visibilitychange', check); window.removeEventListener('research:unauthorized', unauthorized) })
</script>
<template>
  <div class="tecnm-page-layout">
    <AppHeader />
    <nav v-if="auth.isAuthenticated" class="research-navigation" aria-label="Investigación"><router-link to="/dashboard">Inicio</router-link><router-link v-if="auth.isAdmin" to="/document-templates">Plantillas</router-link></nav>
    <main class="tecnm-main-content"><div class="tecnm-container">
      <p v-if="expired && auth.status === 'anonymous'" class="tecnm-alert tecnm-alert-warning" role="status">Tu sesión de Investigación venció. Puedes volver a ingresar desde el portal.</p>
      <p v-if="auth.status === 'unavailable'" class="tecnm-alert tecnm-alert-warning" role="alert">{{ auth.error }}</p>
      <router-view v-if="route.meta.isPublic || auth.status === 'authenticated' || (route.meta.pending && auth.status === 'pending_permissions')" />
      <p v-else role="status">Comprobando acceso…</p>
    </div></main>
    <AppFooter /><ConfirmModal />
  </div>
</template>
