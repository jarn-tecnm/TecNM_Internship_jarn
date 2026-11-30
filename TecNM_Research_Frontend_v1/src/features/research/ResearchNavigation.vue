<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { adminLinks, publicLinks, workLinks } from './resources'
import { visibleLinks } from './shared/resources'

const auth = useAuthStore()
const route = useRoute()
const open = ref(false)
const work = computed(() => visibleLinks(workLinks, {}, auth))
watch(() => route.path, () => { open.value = false })
</script>
<template>
  <nav class="research-navigation research-site-nav" aria-label="Investigación">
    <router-link v-if="auth.isAuthenticated" to="/dashboard">Inicio</router-link>
    <router-link v-for="item in publicLinks" :key="item.to" :to="item.to">{{ item.label }}</router-link>
    <template v-if="auth.status === 'authenticated' || (auth.user && auth.status === 'loading')">
      <router-link v-for="item in work" :key="item.to" :to="item.to">{{ item.label }}</router-link>
      <details v-if="auth.isAdmin" :open="open" @toggle="open = $event.target.open" @keydown.esc="open = false">
        <summary>Gestión</summary>
        <div class="research-nav-menu">
          <router-link v-for="item in adminLinks" :key="item.to" :to="item.to">{{ item.label }}</router-link>
        </div>
      </details>
    </template>
    <router-link v-if="!auth.user" to="/auth/login" class="research-sign-in">Ingresar</router-link>
  </nav>
</template>
