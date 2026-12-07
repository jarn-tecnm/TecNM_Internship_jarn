import { boolChoices } from './fields'

export const search = ['search', 'Buscar por palabra', 'search']
export const includeDeleted = ['includeDeleted', 'Incluir bajas', 'select', { choices: boolChoices }]
export const integer = (key, label, options = {}) => [key, label, 'number', { min: 1, numeric: true, ...options }]
export const choice = (key, label, choices, options = {}) => [key, label, 'select', { choices, ...options }]
export const reference = (key, label, source, options = {}) => [key, label, 'select', { source, numeric: true, ...options }]

export const policy = {
  roles: import.meta.env.VITE_RESEARCH_MANAGE_ROLE_ASSIGNMENTS === 'true',
  statuses: import.meta.env.VITE_RESEARCH_ENABLE_STATUS_CHANGES === 'true',
}

export const access = {
  administration: { role: 'administrator' },
  project: { permission: 'projects.read', adminAllowed: true },
  createProject: { permission: 'projects.edit', adminAllowed: true },
  review: { permission: 'reviews.write' },
  decision: { role: 'academic_authority', permission: 'academic.authorize' },
  export: { permission: 'reports.export' },
}

export function allows(auth, rule) {
  if (!rule) return true
  if (rule.adminAllowed && auth.isAdmin) return true
  return (!rule.role || auth.hasRole(rule.role)) && (!rule.permission || auth.hasPermission(rule.permission))
}

export function fill(pattern, params = {}) {
  if (!pattern) return ''
  return pattern.replace(/:([A-Za-z]+)\b/g, (_, key) => encodeURIComponent(params[key] ?? ''))
}

export const adminFilter = [includeDeleted]
export const itemPath = config => config.detailPath || config.path + '/:' + (config.idKey || 'id')
export const recordApi = config => config.detailApi || config.api + '/:' + (config.idKey || 'id')

export function projectParts(collection, label, path, options = {}) {
  return { key: collection, title: label, path: '/proyectos/:projectId/' + path, api: '/projects/:projectId/' + collection,
    parent: 'projects', scope: access.project, manage: 'project', ...options }
}

export function canChange(config, context) {
  if (config.manage === 'admin') return context.admin
  if (config.manage === 'researcher-profile') {
    const ownId = context.profile?.researcherId
    return context.admin || (ownId != null && String(ownId) === String(context.params.researcherId))
  }
  if (config.manage === 'project') return context.projectWritable
  if (config.manage === 'submit') return context.projectLead && context.auth.hasPermission('projects.submit')
  if (config.manage === 'decision') return allows(context.auth, access.decision)
  if (config.manage === 'review') return allows(context.auth, access.review)
  return false
}

export function visibleLinks(links, params, auth) {
  return (links || []).filter(link => allows(auth, link.scope))
    .map(link => ({ ...link, to: typeof link.to === 'function' ? link.to(auth) : fill(link.to, params) }))
    .filter(link => link.to)
}

export const processingChoices = { in_process: 'En proceso', completed: 'Completado', withdrawn: 'Retirado' }
export const docSection = (owner, param, title = 'Documentos') => ({
  title, api: '/' + owner + '/:' + param + '/documents', documents: true,
})

export { boolChoices }
