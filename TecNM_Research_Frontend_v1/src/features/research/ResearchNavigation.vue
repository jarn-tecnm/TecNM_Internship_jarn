<script setup>
import { ChevronDown, Menu } from '@lucide/vue'
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { adminLinks, publicLinks, workLinks } from './resources'
import { visibleLinks } from './shared/resources'

const auth = useAuthStore()
const route = useRoute()
const menu = ref(null)
const toggle = ref(null)
const groupButtons = ref({})
const mobile = ref(false)
const open = ref('')
const work = computed(() => visibleLinks(workLinks, {}, auth))
const signedIn = computed(() => auth.status === 'authenticated' || (auth.user && ['loading', 'unavailable'].includes(auth.status)))
const groups = computed(() => [
  { id: 'consulta', label: 'Consulta pública', links: publicLinks },
  ...(signedIn.value ? [{ id: 'trabajo', label: 'Investigación', links: work.value }] : []),
  ...(signedIn.value && auth.isAdmin ? [{ id: 'gestion', label: 'Gestión', links: adminLinks }] : []),
].filter(group => group.links.length))

const active = link => route.path === link.to || route.path.startsWith(link.to + '/')
function close() {
  mobile.value = false
  open.value = ''
}
function escape() {
  if (open.value) {
    groupButtons.value[open.value]?.focus()
    open.value = ''
  } else if (mobile.value) {
    close()
    toggle.value?.focus()
  }
}
function outside(event) {
  if (!menu.value?.contains(event.target)) close()
}
watch(() => route.path, close)
onMounted(() => document.addEventListener('pointerdown', outside))
onUnmounted(() => document.removeEventListener('pointerdown', outside))
</script>

<template>
  <nav ref="menu" class="tecnm-navbar research-site-nav" aria-label="Navegación institucional" @keydown.esc="escape">
    <div class="tecnm-container">
      <div class="tecnm-navbar-inner">
        <button ref="toggle" type="button" class="tecnm-nav-toggle" aria-label="Menú principal" title="Menú principal"
          :aria-expanded="mobile" aria-controls="research-navigation" @click="mobile ? close() : mobile = true">
          <Menu :size="22" aria-hidden="true" />
        </button>
        <ul id="research-navigation" class="tecnm-navbar-nav" :class="{ open: mobile }">
          <li v-if="auth.user" class="tecnm-nav-item-standalone">
            <router-link class="tecnm-nav-item" active-class="active" to="/dashboard" @click="close">Inicio</router-link>
          </li>
          <li v-for="group in groups" :key="group.id" class="tecnm-nav-group"
            :class="{ open: open === group.id, 'is-active': group.links.some(active) }">
            <button :ref="node => groupButtons[group.id] = node" type="button" class="tecnm-nav-group-btn"
              :title="group.label" :aria-expanded="open === group.id" :aria-controls="'research-nav-' + group.id" @click="open = open === group.id ? '' : group.id">
              <span class="tecnm-nav-group-label">{{ group.label }}</span>
              <ChevronDown class="tecnm-nav-group-chevron" :size="16" aria-hidden="true" />
            </button>
            <ul :id="'research-nav-' + group.id" class="tecnm-nav-sublist">
              <li v-for="item in group.links" :key="item.to">
                <router-link class="tecnm-nav-item" :class="{ active: active(item) }"
                  :to="item.to" :aria-current="active(item) ? (route.path === item.to ? 'page' : 'location') : undefined" @click="close">{{ item.label }}</router-link>
              </li>
            </ul>
          </li>
          <li v-if="!auth.user" class="tecnm-nav-item-standalone">
            <router-link class="tecnm-nav-item" active-class="active" to="/auth/login" @click="close">Ingresar</router-link>
          </li>
        </ul>
      </div>
    </div>
  </nav>
</template>
