<script setup>
import { formatValue } from '@/features/research/shared/fields'
import ResearchAction from '@/components/common/ResearchAction.vue'
import { computed, ref } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { adminLinks, workLinks } from '@/features/research/resources'
import { visibleLinks } from '@/features/research/shared/resources'
import { useConfirm } from '@/composables/useConfirm'
const auth = useAuthStore(), { confirm } = useConfirm()
const error = ref(''), busy = ref(false)
const pending = computed(() => auth.session && !auth.roles.length)
const shortcuts = computed(() => pending.value ? [] : visibleLinks(workLinks, {}, auth))
async function closeAll() {
  if (!await confirm({ title: 'Cerrar sesiones de Investigación', message: 'Se cerrarán tus sesiones de este módulo en todos los dispositivos. LoginControl y los otros módulos permanecerán abiertos.' })) return
  busy.value = true
  try { await auth.logout(true); window.location.assign('/auth/login') }
  catch { error.value = auth.error }
  finally { busy.value = false }
}
</script>
<template>
  <section class="research-page">
    <header class="tecnm-actions-bar">
      <div>
        <h1 class="tecnm-page-title">Investigación · TecNM Monclova</h1>
        <p class="tecnm-page-subtitle">Proyectos, consulta y gestión académica</p>
      </div>
    </header>
    <div class="tecnm-card"><div class="tecnm-card-body">
    <p>Bienvenido, {{ auth.userDisplayName }}.</p>
    <p v-if="error" class="tecnm-alert tecnm-alert-danger" role="alert">{{ error }}</p>
    <p v-if="pending" role="status">Tu identidad fue verificada. Falta asignar tus permisos en Investigación.</p>
    <p v-else>Roles: {{ auth.roleLabel }}</p>
    <p v-if="auth.session">Vencimiento de la sesión <time class="research-formatted-value research-expiration" :datetime="auth.session.expiresAt">{{ formatValue(auth.session.expiresAt, 'expiresAt') }}</time></p>
    <div class="research-actions">
      <ResearchAction icon="open" :label="item.label" show-label v-for="item in shortcuts" :key="item.to" class="tecnm-btn tecnm-btn-primary" :to="item.to" />
      <ResearchAction icon="logout" label="Cerrar mis sesiones de Investigación" class="tecnm-btn tecnm-btn-secondary" :disabled="busy" @click="closeAll" />
    </div>
    <section v-if="auth.isAdmin" class="research-block">
      <h2>Gestión</h2>
      <nav class="research-section-nav" aria-label="Gestión de Investigación">
        <router-link v-for="item in adminLinks" :key="item.to" :to="item.to">{{ item.label }}</router-link>
      </nav>
    </section>
    </div></div>
  </section>
</template>
