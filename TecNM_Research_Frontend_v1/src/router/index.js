import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', redirect: '/dashboard' },
    { path: '/auth/login', component: () => import('@/views/auth/AccessView.vue'), meta: { isPublic: true, title: 'Acceso institucional' } },
    { path: '/auth/error', component: () => import('@/views/auth/AccessView.vue'), meta: { isPublic: true, title: 'No se pudo completar el acceso' } },
    { path: '/auth/pending', component: () => import('@/views/auth/AccessView.vue'), meta: { requiresAuth: true, pending: true, title: 'Permisos pendientes' } },
    { path: '/forbidden', component: () => import('@/views/auth/AccessView.vue'), meta: { requiresAuth: true, title: 'Acceso no autorizado' } },
    { path: '/dashboard', component: () => import('@/views/auth/ResearchHomeView.vue'), meta: { requiresAuth: true, title: 'Investigación' } },
    { path: '/document-templates', component: () => import('@/views/auth/TemplateListView.vue'), meta: { requiresAuth: true, role: 'administrator', title: 'Plantillas de Investigación' } },
    { path: '/:pathMatch(.*)*', component: () => import('@/views/auth/NotFoundView.vue'), meta: { isPublic: true, title: 'Página no disponible' } },
  ],
  scrollBehavior: () => ({ top: 0 }),
})
router.beforeEach(async to => {
  if (!to.meta.requiresAuth) return true
  const auth = useAuthStore()
  if (auth.status === 'unknown' || auth.status === 'unavailable') await auth.refresh()
  if (auth.status === 'loading') await auth.refresh()
  // La vista de acceso ofrece reintento sin convertir indisponibilidad en sesión inválida.
  if (auth.status === 'unavailable') return { path: '/auth/login', query: { reason: 'unavailable', redirect: to.fullPath } }
  if (!auth.isAuthenticated) return { path: '/auth/login', query: { redirect: to.fullPath } }
  if (auth.status === 'pending_permissions' && !to.meta.pending) return '/auth/pending'
  if (to.meta.role && !auth.hasRole(to.meta.role)) return '/forbidden'
  return true
})
router.afterEach(to => { document.title = `${to.meta.title || 'Investigación'} · TecNM Monclova` })
export default router
