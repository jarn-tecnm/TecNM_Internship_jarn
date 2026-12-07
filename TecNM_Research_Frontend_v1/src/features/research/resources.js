import { resources as people } from './people/resources'
import { resources as projects } from './projects/resources'
import { resources as workflow } from './workflow/resources'
import { resources as operations } from './operations/resources'
import { access, itemPath } from './shared/resources'

const resources = [...people, ...projects, ...workflow, ...operations]
export const byKey = Object.fromEntries(resources.map(config => [config.key, config]))

export const catalogRoutes = ['/gestion/catalogos', '/gestion/catalogos/:catalog'].map(path => ({
  path, component: () => import('./catalogs/CatalogsView.vue'),
  meta: { title: 'Catálogos', researchAccess: access.administration },
}))

const component = () => import('./shared/ResearchPage.vue')
export const researchRoutes = resources.flatMap(config => {
  function route(path, mode, permission) {
    return { path, component, props: { config, mode }, meta: { isPublic: Boolean(config.public), title: config.title, researchAccess: permission } }
  }
  const routes = [route(config.path, 'list', config.listScope || config.scope)]
  if (config.record) routes.push(route(itemPath(config), 'detail', config.scope))
  if (config.createPath) routes.push(route(config.createPath, 'create', config.createScope || config.scope))
  return routes
})

export const publicLinks = [
  { label: 'Convocatorias', to: '/convocatorias' },
  { label: 'Proyectos publicados', to: '/consulta/proyectos' },
  { label: 'Productos publicados', to: '/consulta/productos' },
]
export const workLinks = [
  { label: 'Proyectos', to: '/proyectos', scope: access.project },
  { label: 'Mi perfil', to: auth => auth.profilePath },
  { label: 'Mis dictámenes', to: '/revisiones', scope: access.review },
  { label: 'Resoluciones', to: '/resoluciones', scope: access.decision },
  { label: 'Reportes', to: '/gestion/reportes', scope: access.export },
]
export const adminLinks = [
  { label: 'Usuarios', to: '/gestion/usuarios' },
  { label: 'Investigadores', to: '/investigadores' },
  { label: 'Estudiantes', to: '/estudiantes' },
  { label: 'Cuerpos académicos', to: '/cuerpos-academicos' },
  { label: 'Convocatorias', to: '/gestion/convocatorias' },
  { label: 'Comités', to: '/gestion/comites' },
  { label: 'Archivos', to: '/gestion/documentos' },
  { label: 'Plantillas', to: '/document-templates' },
  { label: 'Catálogos', to: '/gestion/catalogos' },
  { label: 'Auditoría', to: '/gestion/auditoria' },
]
