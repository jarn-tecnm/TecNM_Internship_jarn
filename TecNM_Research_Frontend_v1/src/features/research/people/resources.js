import { access, adminFilter, reference, search, policy } from '../shared/resources'
import { fields } from './fields'

const admin = { scope: access.administration, manage: 'admin' }
const person = { manage: 'admin' }
const adminSub = (key, title, path, api, options) => ({ key, title, api, path, ...admin, ...options })
const researcherSection = (key, title, fields, columns, extra = {}) => ({
  key: 'researcher-' + key, title, path: '/investigadores/:researcherId/' + key, api: '/researchers/:researcherId/' + key,
  parent: 'researchers', ...person, columns, fields, record: true, ...extra,
})

export const resources = [
  { key: 'users', title: 'Usuarios', path: '/gestion/usuarios', api: '/users', idKey: 'userId', ...admin,
    columns: ['givenName', 'familyName', 'isActive'], filters: [[...search, { private: true }]], record: true,
    links: [{ label: 'Roles asignados', to: '/gestion/usuarios/:userId/roles' }] },
  adminSub('user-roles', 'Roles asignados', '/gestion/usuarios/:userId/roles', '/users/:userId/roles', {
    parent: 'users', idKey: 'assignmentId', columns: ['code', 'name', 'isActive'],
    fields: fields.AssignRole, create: policy.roles, remove: policy.roles,
    rowWritable: (row, context) => row.code !== 'administrator' && String(context.auth.user?.id) !== context.params.userId,
    mayCreate: context => String(context.auth.user?.id) !== context.params.userId,
  }),
  { key: 'researchers', title: 'Investigadores', path: '/investigadores', api: '/researchers', idKey: 'researcherId',
    listScope: access.administration, ...person, columns: ['id', 'orcid', 'isActive'], filters: [search, ...adminFilter],
    fields: fields.Researchers, record: true, create: true, edit: true, remove: true, restore: true,
    links: [{ label: 'Adscripciones', to: '/investigadores/:researcherId/organizations' },
      { label: 'Formación', to: '/investigadores/:researcherId/degrees' },
      { label: 'Experiencia', to: '/investigadores/:researcherId/experiences' },
      { label: 'Líneas de investigación', to: '/investigadores/:researcherId/research-lines' }] },
  researcherSection('organizations', 'Adscripciones', fields.ResearchersOrganizations, ['organizationName', 'employeeNumber', 'startsOn', 'endsOn'], { create: true, edit: true, remove: true, restore: true }),
  researcherSection('degrees', 'Formación académica', fields.ResearchersDegrees, ['degreeTitle', 'institutionName', 'graduationYear'], { create: true, edit: true, remove: true, restore: true }),
  researcherSection('experiences', 'Experiencia', fields.ResearchersExperiences, ['positionTitle', 'organizationName', 'startsOn', 'endsOn'], { create: true, edit: true, remove: true, restore: true }),
  researcherSection('research-lines', 'Líneas de investigación', fields.ResearchersResearchLines, ['researchLineId', 'isActive'], { create: true, remove: true, restore: true }),
  { key: 'students', title: 'Estudiantes', subtitle: 'Consulta de perfiles y datos académicos', path: '/estudiantes', api: '/students', idKey: 'studentId',
    listScope: access.administration, ...person, columns: ['studentNumber', 'academicProgramId', 'semester', 'isActive'],
    filters: [search, reference('academicProgramId', 'Programa académico', 'academic-programs'), ...adminFilter],
    fields: fields.Students, record: true, create: true, edit: true, remove: true, restore: true },
  { key: 'academic-groups', title: 'Cuerpos académicos', path: '/cuerpos-academicos', api: '/academic-groups', idKey: 'groupId', ...admin,
    columns: ['name', 'code', 'organizationId', 'isActive'], filters: [search, reference('organizationId', 'Organización', 'organizations'), ...adminFilter],
    fields: fields.AcademicGroups, record: true, create: true, edit: true, remove: true, restore: true, links: [
      { label: 'Integrantes', to: '/cuerpos-academicos/:groupId/integrantes' },
      { label: 'Historial de consolidación', to: '/cuerpos-academicos/:groupId/consolidacion' },
    ] },
  adminSub('academic-group-members', 'Integrantes del cuerpo', '/cuerpos-academicos/:groupId/integrantes', '/academic-groups/:groupId/members', {
    parent: 'academic-groups', columns: ['researcherId', 'startsOn', 'endsOn', 'isLeader'], fields: fields.AcademicGroupsResearchers,
    record: true, create: true, edit: true,
  }),
  adminSub('academic-group-levels', 'Historial de consolidación', '/cuerpos-academicos/:groupId/consolidacion', '/academic-groups/:groupId/level-history', {
    parent: 'academic-groups', columns: ['levelId', 'changedAt', 'reason'], fields: fields.AcademicGroupsStatusHistory, record: true, create: true,
  }),
]
