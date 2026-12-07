import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { catalogRoutes, researchRoutes } from '@/features/research/resources'
import { allows } from '@/features/research/shared/resources'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', redirect: '/convocatorias' },
    { path: '/auth/login', component: () => import('@/views/auth/AccessView.vue'), meta: { entry: true, title: 'Acceso a Investigación' } },
    { path: '/auth/error', component: () => import('@/views/auth/AccessView.vue'), meta: { entry: true, title: 'No se pudo completar el acceso' } },
    { path: '/auth/pending', redirect: '/dashboard' },
    { path: '/forbidden', redirect: '/dashboard' },
    { path: '/dashboard', component: () => import('@/views/auth/ResearchHomeView.vue'), meta: { title: 'Investigación' } },
    { path: '/perfil', meta: { profileRedirect: true } },
    ...researchRoutes,
    ...catalogRoutes,
    { path: '/:pathMatch(.*)*', name: 'not-found', component: () => import('@/views/auth/NotFoundView.vue'), meta: { title: 'Página no disponible' } },
  ],
  scrollBehavior: () => ({ top: 0 }),
})

export const passwordResetHash = /^#restablecer=([0-9a-f]{32}\.[0-9a-f]{64})$/i

export function returnAfterLogin(redirect) {
  if (typeof redirect === 'string' && redirect.startsWith('/') && !redirect.startsWith('//') &&
      !redirect.includes('\\')) {
    const target = router.resolve(redirect)
    if (target.matched.length && !target.meta.entry && target.name !== 'not-found') return target
  }
  return router.resolve('/dashboard')
}

function isOpen(to) {
  return to.meta.entry || (to.meta.isPublic && !to.meta.researchAccess)
}

export function sessionRedirect(to, auth) {
  if (isOpen(to)) return
  if (!auth.isAuthenticated || auth.status === 'unavailable')
    return { path: '/auth/login', query: { redirect: to.fullPath }, replace: true }
  if (to.path !== '/dashboard' &&
      (auth.status === 'pending_permissions' || !allows(auth, to.meta.researchAccess)))
    return { path: '/dashboard', replace: true }
}

router.beforeEach(async to => {
  if (isOpen(to)) return
  const auth = useAuthStore()
  await auth.refresh()
  const redirect = sessionRedirect(to, auth)
  if (redirect) return redirect
  if (to.meta.profileRedirect) return { path: auth.profilePath || '/dashboard', replace: true }
})

router.afterEach(async (to, from, failure) => {
  if (failure) return
  document.title = `${to.meta.title || 'Investigación'} · TecNM Monclova`
  if (!isOpen(to)) return

  // Las vistas abiertas pueden mostrarse mientras la API confirma la sesión.
  const auth = useAuthStore()
  await auth.refresh()
  if (router.currentRoute.value !== to || to.path !== '/auth/login' || to.query.verificar === '1') return

  // El flujo de restablecimiento conserva su formulario al quitar el token de la URL.
  if (passwordResetHash.test(to.hash) || (from.path === to.path && passwordResetHash.test(from.hash))) return

  if (auth.status === 'authenticated' || auth.status === 'pending_permissions')
    await router.replace(returnAfterLogin(to.query.redirect).fullPath)
})
export default router
