import { access, adminFilter, reference, search, policy } from '../shared/resources'
import { fields } from './fields'

const admin = { scope: access.administration, manage: 'admin' }
const person = { manage: 'admin' }
const adminSub = (key, title, path, api, options) => ({ key, title, api, path, ...admin, ...options })
const researcherSection = (key, title, fields, columns, extra = {}) => ({
  key: 'researcher-' + key, title, path: '/investigadores/:researcherId/' + key, api: '/researchers/:researcherId/' + key,
  parent: 'researchers', manage: 'researcher-profile', columns, fields, record: true,
  removeScope: access.administration, ...extra,
})

const userFields = [
  ['givenName', 'Nombre', 'text', { required: true, maxLength: 150 }],
  ['familyName', 'Apellidos', 'text', { required: true, maxLength: 200 }],
  ['email', 'Correo', 'email', { required: true, maxLength: 320 }],
  ['isActive', 'Activo', 'checkbox', { defaultValue: true }],
  ['roleIds', 'Roles', 'roles'],
]

export const resources = [
  { key: 'users', title: 'Usuarios', path: '/gestion/usuarios', api: '/users', idKey: 'userId', ...admin,
    columns: ['givenName', 'familyName', 'email', 'roles', 'isActive'],
    detailColumns: ['givenName', 'familyName', 'email', 'roles', 'isActive', 'testLoginDetail'],
    filters: [[...search, { private: true }]], record: true, create: true, edit: true, active: true, fields: userFields,
    createLabel: 'Agregar usuario', mayCreate: context => Boolean(context.userCapabilities?.temporaryAccounts || context.userCapabilities?.localAccounts),
    rowWritable: (row, context) => row.id != null && row.id !== context.auth.user?.id &&
      !row.roles?.some(role => role.code === 'administrator'),
    actions: [{ label: 'Restablecer contraseña', method: 'post', api: '/users/:userId/reset-password',
      when: (row, context) => row.isActive && context.userCapabilities?.temporaryAccounts,
      confirmation: 'Se restablecerá el acceso con la contraseña temporal de pruebas y se cerrarán sus sesiones de pruebas.' },
    { label: 'Enviar enlace de contraseña', method: 'post', api: '/users/:userId/reset-password',
      when: (row, context) => row.isActive && context.userCapabilities?.localAccounts,
      confirmation: 'Research enviará un enlace de un solo uso al correo de esta cuenta.' }],
    links: [{ label: 'Roles asignados', to: '/gestion/usuarios/:userId/roles' }] },
  adminSub('user-roles', 'Roles asignados', '/gestion/usuarios/:userId/roles', '/users/:userId/roles', {
    parent: 'users', idKey: 'assignmentId', columns: ['name', 'isActive'],
    fields: fields.AssignRole, create: true, remove: true,
    rowWritable: (row, context) => Boolean(context.userCapabilities?.manageRoles || policy.roles) && row.code !== 'administrator' && String(context.auth.user?.id) !== context.params.userId,
    mayCreate: context => Boolean(context.userCapabilities?.manageRoles || policy.roles) && String(context.auth.user?.id) !== context.params.userId,
  }),
  { key: 'researchers', title: 'Investigadores', path: '/investigadores', api: '/researchers', idKey: 'researcherId',
    listScope: access.administration, ...person, columns: ['userName', 'orcid', 'isActive'], filters: [search, ...adminFilter],
    fields: fields.Researchers, record: true, create: true, edit: true, remove: true, restore: true,
    links: [{ label: 'Adscripciones', to: '/investigadores/:researcherId/organizations' },
      { label: 'Formación', to: '/investigadores/:researcherId/degrees' },
      { label: 'Experiencia', to: '/investigadores/:researcherId/experiences' },
      { label: 'Líneas de investigación', to: '/investigadores/:researcherId/research-lines' }] },
  researcherSection('organizations', 'Adscripciones', fields.ResearchersOrganizations,
    ['organizationName', 'employeeNumber', 'startsOn', 'endsOn', 'isActive'], {
      create: true, edit: true, active: true, activeFromList: true, remove: true, restore: true,
      createLabel: 'Agregar adscripción',
    }),
  researcherSection('degrees', 'Formación académica', fields.ResearchersDegrees,
    ['degreeTitle', 'institutionName', 'graduationYear'], {
      create: true, edit: true, remove: true, restore: true, createLabel: 'Agregar formación académica',
    }),
  researcherSection('experiences', 'Experiencia', fields.ResearchersExperiences,
    ['positionTitle', 'organizationName', 'startsOn', 'endsOn'], {
      create: true, edit: true, remove: true, restore: true, createLabel: 'Agregar experiencia',
    }),
  researcherSection('research-lines', 'Líneas de investigación', fields.ResearchersResearchLines,
    ['researchLineName', 'academicFieldName', 'isActive'], {
      filters: [search, reference('academicFieldId', 'Campo académico', 'academic-fields')],
      create: true, remove: true, removeFromList: true, restore: true, removeScope: null,
      createLabel: 'Vincular línea de investigación',
      createFields: [
        reference('academicFieldId', 'Campo académico', 'academic-fields', { uiOnly: true }),
        ...fields.ResearchersResearchLines.map(([key, label, type, options]) => key === 'researchLineId'
          ? [key, label, type, { ...options, dependsOn: 'academicFieldId' }]
          : [key, label, type, options]),
      ],
    }),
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
