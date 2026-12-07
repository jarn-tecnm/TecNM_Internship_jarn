<script setup>
import ResearchAction from '@/components/common/ResearchAction.vue'
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import logo from '@/assets/images/tecnm-isologo.svg'
const auth = useAuthStore(), router = useRouter(), error = ref(''), busy = ref(false)
async function close() {
  busy.value = true; error.value = ''
  try { await auth.logout(); await router.replace('/auth/login') }
  catch { error.value = auth.error }
  finally { busy.value = false }
}
</script>
<template>
  <header class="tecnm-header"><div class="tecnm-container"><div class="tecnm-header-inner">
    <div class="tecnm-brand"><img :src="logo" class="tecnm-brand-logo" alt="TecNM"><div class="tecnm-brand-text"><span class="tecnm-brand-title">Tecnológico Nacional de México</span><span class="tecnm-brand-subtitle">Sistema de Investigación · Campus Monclova</span></div></div>
    <div v-if="auth.user" class="research-actions"><span>{{ auth.userDisplayName }}</span><ResearchAction icon="logout" label="Cerrar Investigación" class="tecnm-btn tecnm-btn-secondary" :disabled="busy" @click="close" /></div>
  </div><p v-if="error" role="alert">{{ error }}</p></div></header>
</template>
