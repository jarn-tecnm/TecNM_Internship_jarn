import { access, choice, reference, boolChoices, projectParts, search, policy, docSection } from '../shared/resources'
import { fields } from './fields'

const project = { scope: access.project, manage: 'project' }
const child = (key, title, path, api, options) => ({ key, title, path, api, ...project, ...options })
const bas = '/proyectos/:projectId'
const plan = bas + '/plan'
const obj = plan + '/objetivos/:objectiveId'
const mile = obj + '/hitos/:milestoneId'
const act = mile + '/actividades/:activityId'
const fin = bas + '/finanzas'
const projOutput = bas + '/productos/:outputId'

const link = (label, to, scope) => ({ label, to, scope })
const readBlock = (title, api) => ({ title, api })
const track = (key, title, path, api, parent, fields, columns, documents) => ({
  key, title, path, api, ...project, parent, fields, columns, record: true,
  create: policy.statuses, createLabel: 'Registrar cambio',
  blocks: documents ? [docSection(documents, 'id', 'Evidencias')] : undefined,
})

export const projectFilters = [
  search, reference('organizationId', 'Organización', 'organizations'),
  reference('researcherId', 'Investigador', 'researchers', { private: true }),
  reference('studentId', 'Estudiante', 'students', { private: true }),
  reference('academicGroupId', 'Cuerpo académico', 'academic-groups'),
  reference('researchLineId', 'Línea de investigación', 'research-lines'),
  reference('statusId', 'Estado', 'project-statuses'), choice('isManagedInPlatform', 'Gestión en la plataforma', boolChoices),
]

export const resources = [
  { key: 'projects', title: 'Proyectos', subtitle: 'Consulta y seguimiento de proyectos de investigación', path: '/proyectos', api: '/projects', idKey: 'projectId', ...project,
    record: true, create: true, edit: true, remove: true, restore: true, active: true, visibility: true, adminLifecycle: true,
    createPath: '/proyectos/nuevo', createScope: access.createProject,
    fields: fields.Project, createFields: fields.CreateProject, groups: { initialLead: fields.InitialProjectLead },
    columns: ['title', 'referenceCode', 'startsOn', 'endsOn', 'isManagedInPlatform', 'isVisible'], filters: projectFilters,
    detailColumns: ['referenceCode', 'organizationId', 'status', 'lead', 'startsOn', 'endsOn', 'isManagedInPlatform', 'isActive',
      'isVisible', 'abstract', 'problemStatement', 'justification', 'theoreticalFramework', 'methodology', 'expectedResults', 'bibliographicReferences',
      'objectivesProgressPercentage', 'milestonesProgressPercentage', 'activitiesProgressPercentage', 'notes'],
    blocks: [readBlock('Resumen del proyecto', '/projects/:projectId/summary')],
    links: [link('Equipo', bas + '/equipo'), link('Plan y seguimiento', plan), link('Documentos', bas + '/documentos'),
      { ...link('Finanzas', fin), financial: true }, link('Productos', bas + '/productos'), link('Postulaciones', bas + '/postulaciones'), link('Envíos', bas + '/envios')] },
  { key: 'project-team', title: 'Equipo del proyecto', path: bas + '/equipo', parent: 'projects', ...project,
    links: [link('Investigadores', bas + '/equipo/investigadores'), link('Estudiantes', bas + '/equipo/estudiantes'),
      link('Líneas de investigación', bas + '/equipo/lineas'), link('Cuerpos académicos', bas + '/equipo/cuerpos'),
      link('Historial de responsables', bas + '/equipo/responsables')],
    actions: [{ label: 'Cambiar responsable', icon: 'edit', api: '/projects/:projectId/lead-changes', method: 'post', fields: fields.ChangeLead,
      confirmation: 'El integrante seleccionado será el nuevo responsable. El anterior quedará en el historial.' }] },
  projectParts('researchers', 'Investigadores del proyecto', 'equipo/investigadores', {
    key: 'project-researchers', parent: 'project-team', fields: fields.ProjectsResearchers,
    columns: ['researcherId', 'researcherRoleId', 'startsOn', 'endsOn', 'contribution'], record: true, create: true, edit: true }),
  projectParts('students', 'Estudiantes del proyecto', 'equipo/estudiantes', {
    key: 'project-students', parent: 'project-team', fields: fields.ProjectsStudents,
    columns: ['studentId', 'activities', 'startsOn', 'endsOn'], record: true, create: true, edit: true }),
  projectParts('research-lines', 'Líneas del proyecto', 'equipo/lineas', {
    parent: 'project-team', fields: fields.ProjectsResearchLines, columns: ['researchLineId', 'isActive'], record: true, create: true, remove: true, restore: true }),
  projectParts('academic-groups', 'Cuerpos vinculados', 'equipo/cuerpos', {
    key: 'project-groups', parent: 'project-team', fields: fields.ProjectsAcademicGroups,
    columns: ['academicGroupId', 'isActive'], record: true, create: true, remove: true, restore: true }),
  projectParts('lead-history', 'Historial de responsables', 'equipo/responsables', {
    parent: 'project-team', record: true, columns: ['projectResearcherId', 'startsAt', 'endsAt', 'isCurrent', 'changeReason'] }),
  { key: 'project-documents', title: 'Documentos del proyecto', path: bas + '/documentos', parent: 'projects', ...project,
    blocks: [docSection('projects', 'projectId', '')] },
  { key: 'plan', title: 'Plan y seguimiento', path: plan, parent: 'projects', ...project,
    links: [link('Objetivos', plan + '/objetivos'), link('Historial del proyecto', plan + '/historial')],
    blocks: [readBlock('Estado del proyecto', '/projects/:projectId/current-status'), readBlock('Plan de trabajo', '/projects/:projectId/work-plan')] },
  child('objectives', 'Objetivos', plan + '/objetivos', '/projects/:projectId/objectives', {
    idKey: 'objectiveId', parent: 'plan', fields: fields.Objectives, columns: ['description', 'objectiveType', 'isActive'],
    record: true, create: true, edit: true, remove: true, restore: true,
    links: [link('Hitos', obj + '/hitos'), link('Historial del objetivo', obj + '/historial')],
    blocks: [readBlock('Estado del objetivo', '/objectives/:objectiveId/current-status')] }),
  child('milestones', 'Hitos', obj + '/hitos', '/objectives/:objectiveId/milestones', {
    idKey: 'milestoneId', parent: 'objectives', fields: fields.Milestones, columns: ['title', 'dueOn', 'isActive'],
    record: true, create: true, edit: true, remove: true, restore: true,
    links: [link('Actividades', mile + '/actividades'), link('Historial del hito', mile + '/historial')],
    blocks: [readBlock('Estado del hito', '/milestones/:milestoneId/current-status')] }),
  child('activities', 'Actividades', mile + '/actividades', '/milestones/:milestoneId/activities', {
    idKey: 'activityId', parent: 'milestones', fields: fields.Activities, columns: ['title', 'startsOn', 'endsOn', 'responsibleParticipantId'],
    record: true, create: true, edit: true, remove: true, restore: true,
    links: [link('Historial de la actividad', act + '/historial')],
    blocks: [readBlock('Estado de la actividad', '/activities/:activityId/current-status')] }),
  track('project-history', 'Historial del proyecto', plan + '/historial', '/projects/:projectId/status-history', 'plan',
    fields.ProjectsStatus, ['statusId', 'reason', 'changedAt']),
  track('objective-history', 'Historial del objetivo', obj + '/historial', '/objectives/:objectiveId/status-history', 'objectives',
    fields.ObjectivesStatus, ['statusId', 'completionPercentage', 'reason', 'changedAt'], 'objectives/status-history'),
  track('milestone-history', 'Historial del hito', mile + '/historial', '/milestones/:milestoneId/status-history', 'milestones',
    fields.MilestonesStatus, ['statusId', 'completionPercentage', 'reason', 'changedAt'], 'milestones/status-history'),
  track('activity-history', 'Historial de la actividad', act + '/historial', '/activities/:activityId/status-history', 'activities',
    fields.ActivitiesStatus, ['statusId', 'completionPercentage', 'reason', 'changedAt'], 'activities/status-history'),
  { key: 'finance', title: 'Finanzas del proyecto', path: fin, parent: 'projects', ...project,
    blocks: [readBlock('Resumen financiero', '/projects/:projectId/financial-summary')],
    links: [link('Partidas presupuestales', fin + '/partidas'), link('Financiamiento', fin + '/fuentes')] },
  projectParts('budget-items', 'Partidas presupuestales', 'finanzas/partidas', {
    parent: 'finance', idKey: 'budgetItemId', columns: ['description', 'budgetCategoryId', 'quantity', 'unitCost'],
    fields: fields.ProjectsBudgetItems, record: true, create: true, edit: true, remove: true, restore: true,
    links: [link('Gastos', fin + '/partidas/:budgetItemId/gastos')], blocks: [docSection('budget-items', 'budgetItemId', 'Soportes')] }),
  child('expenses', 'Gastos de la partida', fin + '/partidas/:budgetItemId/gastos', '/budget-items/:budgetItemId/expenses', {
    parent: 'budget-items', columns: ['description', 'spentOn', 'amount', 'supplierName'], fields: fields.ProjectsExpenses,
    record: true, create: true, edit: true, remove: true, restore: true, blocks: [docSection('expenses', 'id', 'Comprobantes')] }),
  projectParts('funding', 'Financiamiento', 'finanzas/fuentes', {
    parent: 'finance', columns: ['referenceNumber', 'requestedAmount', 'approvedAmount', 'receivedAmount'],
    fields: fields.ProjectsFunding, record: true, create: true, edit: true, remove: true, restore: true,
    blocks: [docSection('funding', 'id', 'Convenios y soportes')] }),
  projectParts('outputs', 'Productos del proyecto', 'productos', {
    idKey: 'outputId', record: true, columns: ['title', 'outputTypeId', 'producedOn', 'isVisible'], filters: [
      reference('outputTypeId', 'Tipo de producto', 'output-types'), ['producedFrom', 'Producción desde', 'date'], ['producedTo', 'Producción hasta', 'date'],
    ], fields: fields.ResearchOutputs, create: true, edit: true, remove: true, restore: true,
    links: [link('Autorías', projOutput + '/autorias')], blocks: [docSection('outputs', 'outputId')],
  }),
  child('authors', 'Autorías', projOutput + '/autorias', '/outputs/:outputId/authors', {
    parent: 'outputs', columns: ['researcherId', 'authorOrder', 'isCorrespondingAuthor', 'contribution'], fields: fields.ResearchOutputsResearchers,
    record: true, create: true, edit: true, remove: true, restore: true,
  }),
]
