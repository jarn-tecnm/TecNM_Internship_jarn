<script setup>
import { onMounted, onUnmounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { sessionRedirect } from '@/router'
import { useAuthStore } from '@/stores/auth'
import AppHeader from '@/components/layout/AppHeader.vue'
import ResearchNavigation from '@/features/research/ResearchNavigation.vue'
import AppFooter from '@/components/layout/AppFooter.vue'
import ConfirmModal from '@/components/common/ConfirmModal.vue'
const route = useRoute(), router = useRouter(), auth = useAuthStore()
const expired = ref(false)
let timer
function scheduleCheck(session) {
  clearTimeout(timer)
  if (!session) return
  const remaining = Math.min(Date.parse(session.expiresAt), Date.parse(session.idleExpiresAt)) - Date.now()
  // Otras peticiones pueden haber renovado la actividad desde la última consulta.
  if (remaining > 0) timer = setTimeout(check, remaining + 100)
}
watch(() => auth.session, scheduleCheck, { immediate: true })

async function check() {
  if (document.visibilityState !== 'visible') return
  const current = router.currentRoute.value
  if (!current.matched.length || current.meta.entry) return
  const hadSession = Boolean(auth.user)
  await auth.refresh()
  if (router.currentRoute.value !== current) return
  if (hadSession && auth.status === 'anonymous') expired.value = true
  const destination = sessionRedirect(current, auth)
  if (destination) await router.replace(destination)
}
async function unauthorized() {
  auth.clear()
  expired.value = true
  const destination = sessionRedirect(route, auth)
  if (destination) await router.replace(destination)
}
onMounted(() => {
  document.addEventListener('visibilitychange', check)
  window.addEventListener('research:unauthorized', unauthorized)
})
onUnmounted(() => { clearTimeout(timer); document.removeEventListener('visibilitychange', check); window.removeEventListener('research:unauthorized', unauthorized) })
</script>
<template>
  <div class="tecnm-page-layout">
    <AppHeader />
    <ResearchNavigation />
    <main class="tecnm-main-content"><div class="tecnm-container">
      <p v-if="expired && auth.status === 'anonymous'" class="tecnm-alert tecnm-alert-warning" role="status">Tu sesión de Investigación venció. Vuelve a iniciar sesión.</p>
      <p v-if="auth.status === 'unavailable'" class="tecnm-alert tecnm-alert-warning" role="alert">{{ auth.error }}</p>
      <router-view :key="route.path" v-if="route.meta.entry || (route.meta.isPublic && !route.meta.researchAccess) || auth.user" />
      <p v-else role="status">Comprobando acceso…</p>
    </div></main>
    <AppFooter /><ConfirmModal />
  </div>
</template>
