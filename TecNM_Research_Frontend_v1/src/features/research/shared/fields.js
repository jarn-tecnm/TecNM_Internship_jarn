export const boolChoices = { true: 'Sí', false: 'No' }

const catalogs = new Set([
  'organization-types', 'document-templates', 'organizations', 'academic-programs', 'academic-fields', 'research-lines', 'degree-levels', 'academic-group-levels',
  'currencies', 'researcher-roles', 'project-statuses', 'objective-statuses', 'milestone-statuses',
  'activity-statuses', 'budget-categories', 'funding-sources', 'output-types', 'committee-roles',
  'review-statuses', 'review-outcomes', 'academic-authorization-statuses', 'roles',
])
const adminSources = new Set(['users', 'researchers', 'students', 'academic-groups', 'committees'])
const types = { 'call-types': '/call-types/options', 'document-types': '/document-types/options' }

export function referenceSource(source, context) {
  const { admin, projectId, committeeId, permittedTypes, initialLead, profile } = context
  if (context.public) return ['organizations', 'research-lines', 'call-types', 'output-types', 'researchers'].includes(source)
    ? { path: '/public/reference-data/' + source + '/options' } : null
  if (source === 'researchers' && !admin && initialLead) return profile?.researcherId
    ? { items: [{ id: profile.researcherId, label: 'Mi perfil de investigador' }] }
    : { items: [] }
  if (source === 'committees' && !admin && (context.auth?.hasPermission('projects.submit') || context.auth?.hasPermission('academic.authorize')))
    return { path: '/reference-data/committees/options' }
  if (adminSources.has(source)) return admin ? { path: '/' + source } : null
  if (source === '@decision-document' && projectId) return {
    path: '/projects/' + projectId + '/documents', valueKey: 'documentId',
    params: context.decisionDocumentTypeId ? { documentTypeId: context.decisionDocumentTypeId } : undefined,
  }
  if (source === 'document-types' && !admin) return permittedTypes ? { items: permittedTypes } : { path: '/reference-data/document-types/options' }
  if (source === 'calls') return { path: admin ? '/calls/options' : '/calls/open' }
  if (types[source]) return { path: types[source] }
  if (catalogs.has(source)) return {
    path: '/reference-data/' + source + '/options',
    excludedCode: source === 'roles' ? 'administrator' : source === 'review-statuses' && context.editing ? 'completed' : undefined,
  }
  if (source === '@project-list') return { path: '/projects' }
  if (source === '@members' && projectId) return { path: '/projects/' + projectId + '/researchers' }
  if (source === '@applications' && projectId) return { path: '/projects/' + projectId + '/applications' }
  if (source === '@funding' && projectId) return { path: '/projects/' + projectId + '/funding' }
  if (source === '@committee-members' && committeeId) return { path: '/committees/' + committeeId + '/members' }
  return null
}

function localTime(value) {
  const time = new Date(value)
  if (!Number.isFinite(time.getTime())) return ''
  return new Date(time.getTime() - time.getTimezoneOffset() * 60000).toISOString().slice(0, 16)
}

export const isCodeField = key => /code$/i.test(key)

export function formValues(fields, row = {}, groups = {}) {
  return Object.fromEntries(fields.map(([key, , type, opts = {}]) => {
    const value = row[key]
    if (type === 'roles') return [key, row.roles?.map(role => role.id) || []]
    if (type === 'group') return [key, formValues(groups[key], value || {})]
    if (type === 'datetime-local') return [key, value ? localTime(value) : '']
    if (type === 'text' && isCodeField(key)) return [key, String(value ?? opts.defaultValue ?? '').toUpperCase()]
    return [key, value ?? opts.defaultValue ?? (type === 'checkbox' ? false : '')]
  }))
}

export function requestValues(fields, values, groups = {}) {
  const body = {}
  for (const [key, , type, opts = {}] of fields) {
    if (opts.uiOnly) continue
    const value = values[key]
    if (type === 'group') body[key] = requestValues(groups[key], value, groups)
    else if (value === '' || value == null) {
      // Los campos opcionales del PUT deben poder limpiarse.
      if (opts.nullable) body[key] = null
    } else if (type === 'datetime-local') {
      const date = new Date(value)
      if (Number.isFinite(date.getTime())) body[key] = date.toISOString()
    } else if (type === 'roles') body[key] = value.map(Number)
    else if (opts.numeric) body[key] = Number(value)
    else if (type === 'text' && isCodeField(key)) body[key] = String(value).trim().toUpperCase()
    else body[key] = typeof value === 'string' ? value.trim() : value
  }
  return body
}

export function filterValues(fields, values) {
  return requestValues(fields, values)
}

const wordLabels = {
  id: 'Identificador', title: 'Título', name: 'Nombre', code: 'Código', label: 'Nombre', description: 'Descripción',
  referenceCode: 'Código de referencia', organizationName: 'Organización',
  givenName: 'Nombre', familyName: 'Apellidos', displayName: 'Nombre', email: 'Correo', institutionName: 'Institución',
  academicFieldName: 'Campo académico', researchLineName: 'Línea de investigación',
  project: 'Proyecto', participants: 'Participantes', leadHistory: 'Historial de responsables', milestones: 'Hitos',
  activities: 'Actividades', researchLines: 'Líneas de investigación', academicGroups: 'Cuerpos académicos',
  generalRequirements: 'Requisitos generales', documentRequirements: 'Requisitos documentales', documents: 'Documentos',
  file: 'Archivo', association: 'Relación documental', problemStatement: 'Planteamiento del problema',
  justification: 'Justificación', theoreticalFramework: 'Marco teórico', expectedResults: 'Resultados esperados',
  methodology: 'Metodología', bibliographicReferences: 'Referencias bibliográficas', milestoneId: 'Hito', objectiveId: 'Objetivo',
  mediaType: 'Formato', documentTypeId: 'Tipo documental', startsAt: 'Inicio', endsAt: 'Término',
  lead: 'Responsable', currentDecision: 'Resolución vigente', currentStatus: 'Estado actual', status: 'Estado',
  statusId: 'Estado', reviewStatusId: 'Estado del dictamen', processingStatus: 'Tramitación', reason: 'Motivo',
  roleName: 'Rol', openedAt: 'Apertura', opensAt: 'Apertura', closesAt: 'Cierre', createdAt: 'Registro', changedAt: 'Fecha del cambio',
  startsOn: 'Inicio', endsOn: 'Término', dueOn: 'Fecha límite', submittedAt: 'Recepción', decidedAt: 'Fecha de resolución',
  completedAt: 'Fecha de finalización', uploadedAt: 'Fecha de carga', updatedAt: 'Última actualización', versionNumber: 'Versión',
  active: 'Activo', visible: 'Visible', isActive: 'Activo', isVisible: 'Visible', isCurrent: 'Vigente',
  documentTypeName: 'Tipo documental', originalFileName: 'Archivo', action: 'Acción', document: 'Documento',
  entityTable: 'Entidad', entitySchema: 'Área', actorUserId: 'Actor', changedBy: 'Registrado por', createdBy: 'Registrado por',
  sizeBytes: 'Tamaño en bytes', occurredAt: 'Fecha del evento', statusName: 'Estado', notes: 'Notas', academicProgramName: 'Programa académico', callTypeName: 'Tipo de convocatoria', applicationNumber: 'Número de postulación',
  changedByName: 'Registrado por', uploadedByName: 'Cargado por', projectResearcherId: 'Integrante responsable',
  researcherId: 'Investigador', studentId: 'Estudiante', academicGroupId: 'Cuerpo académico', researchLineId: 'Línea de investigación',
  researcherRoleId: 'Rol en el proyecto', outputTypeId: 'Tipo de producto', userName: 'Nombre', actorUserName: 'Actor', roles: 'Roles', currencyId: 'Moneda', budgetCategoryId: 'Rubro',
  organizationId: 'Organización', fundingSourceId: 'Fuente', currentDecisionStatusId: 'Estado de la resolución', committeeMemberId: 'Integrante del comité', producedOn: 'Fecha de producción',
  researcherName: 'Investigador', studentName: 'Estudiante', studentNumber: 'Matrícula', completionPercentage: 'Avance',
  assessment: 'Valoración', rationale: 'Fundamento', outcomeId: 'Resultado', abstract: 'Resumen',
  fileName: 'Archivo', workflowStage: 'Etapa', isRequired: 'Obligatorio', isManagedInPlatform: 'Gestión en plataforma',
  researchers: 'Investigadores', students: 'Estudiantes', objectives: 'Objetivos', outputs: 'Productos',
  projectId: 'Proyecto', submissionId: 'Expediente', budgetTotal: 'Presupuesto total', spentTotal: 'Gasto total',
  currencyCode: 'Moneda', totalRequested: 'Total solicitado', totalApproved: 'Total aprobado',
  totalReceived: 'Total recibido', committeeId: 'Comité', applicationId: 'Postulación', orcid: 'ORCID', doi: 'DOI',
  objectiveType: 'Tipo de objetivo', responsibleParticipantId: 'Responsable', authorOrder: 'Orden de autoría',
  outcome: 'Resultado', documentId: 'Documento', actor: 'Actor', before: 'Antes', after: 'Después',
  academicProgramId: 'Programa académico', activitiesProgressPercentage: 'Avance de actividades',
  amount: 'Importe', approvedAmount: 'Importe aprobado', awardedOn: 'Fecha de asignación',
  bibliographicCitation: 'Cita bibliográfica', call: 'Convocatoria', callId: 'Convocatoria', callTypeId: 'Tipo de convocatoria',
  changeReason: 'Motivo del cambio', committeeRoleId: 'Rol en el comité', contribution: 'Contribución',
  degreeLevelId: 'Nivel de estudios', degreeTitle: 'Título obtenido', displayOrder: 'Orden',
  employeeNumber: 'Número de empleado', externalUrl: 'Enlace externo', fundingId: 'Financiamiento',
  graduationYear: 'Año de graduación', isCorrespondingAuthor: 'Autor de correspondencia', isLeader: 'Responsable',
  levelId: 'Nivel de consolidación', milestonesProgressPercentage: 'Avance de hitos',
  objectivesProgressPercentage: 'Avance de objetivos', positionTitle: 'Puesto', professionalLicense: 'Cédula profesional',
  professionalSummary: 'Resumen profesional', quantity: 'Cantidad', receiptNumber: 'Número de comprobante',
  receivedAmount: 'Importe recibido', referenceNumber: 'Número de referencia', requestedAmount: 'Importe solicitado',
  requirements: 'Requisitos', researchInterests: 'Intereses de investigación', reviewedAt: 'Fecha del dictamen',
  roleId: 'Rol', roleIds: 'Roles', role: 'Rol', semester: 'Semestre', spentOn: 'Fecha del gasto',
  supplierName: 'Proveedor', unitCost: 'Costo unitario', userId: 'Usuario', deletedAt: 'Fecha de baja',
  sourceAttemptId: 'Intento de acceso', sha256: 'Huella digital', from: 'Desde', to: 'Hasta',
  revision: 'Revisión', year: 'Año', subject: 'Asunto', date: 'Fecha', time: 'Hora', expiresAt: 'Vencimiento',
  before: 'Antes', after: 'Después', members: 'Integrantes', decisions: 'Resoluciones', reviews: 'Dictámenes', result: 'Resultado', budgetItems: 'Partidas presupuestales',
  categoryId: 'Categoría', size: 'Tamaño', isDeleted: 'Dado de baja', isPublished: 'Publicado', publishedAt: 'Publicación',
}
const auditActions = {
  create: 'Alta', update: 'Actualización', rename: 'Cambio de nombre', delete: 'Baja', restore: 'Restauración', activate: 'Activación',
  deactivate: 'Desactivación', assign_role: 'Asignación de rol', revoke_role: 'Revocación de rol',
  reset_password: 'Restablecimiento de contraseña', status_change: 'Cambio de estado', upload: 'Carga', submit: 'Envío',
}
const auditAreas = {
  access: 'Acceso', academic: 'Académica', research: 'Investigación', applications: 'Postulaciones',
  documents: 'Documentos', reviews: 'Evaluación', audit: 'Auditoría', finance: 'Finanzas', public: 'Pública',
}
const auditEntities = {
  users: 'Usuarios', users_roles: 'Roles de usuarios', calls: 'Convocatorias', researchers: 'Investigadores',
  students: 'Estudiantes', projects: 'Proyectos', documents: 'Documentos', document_templates: 'Plantillas',
  academic_groups: 'Cuerpos académicos', research_lines: 'Líneas de investigación', committees: 'Comités',
  submissions: 'Envíos', reviews: 'Dictámenes', academic_decisions: 'Resoluciones académicas',
  outputs: 'Productos', objectives: 'Objetivos', milestones: 'Hitos', activities: 'Actividades',
  budget_items: 'Partidas presupuestales', funding: 'Financiamiento', expenses: 'Gastos',
  organization_types: 'Tipos de organización', organizations: 'Organizaciones', academic_programs: 'Programas académicos',
  academic_fields: 'Campos académicos', degree_levels: 'Grados académicos', academic_group_levels: 'Niveles de cuerpos académicos',
  call_types: 'Tipos de convocatoria', document_types: 'Tipos de archivo', currencies: 'Monedas',
  budget_categories: 'Rubros de presupuesto', funding_sources: 'Fuentes de financiamiento', researchers_roles: 'Roles de investigadores',
  project_statuses: 'Estados de proyectos', objective_statuses: 'Estados de objetivos', milestone_statuses: 'Estados de hitos',
  activity_statuses: 'Estados de actividades', research_outputs_types: 'Tipos de producto de investigación',
  committee_roles: 'Roles de comité', review_outcomes: 'Resultados de dictamen', review_statuses: 'Estados de dictamen',
  academic_authorization_statuses: 'Estados de autorización académica', roles: 'Roles de acceso', permissions: 'Permisos de acceso',
}

const valueLabels = {
  in_process: 'En proceso', completed: 'Completado', withdrawn: 'Retirado', pending: 'Pendiente',
  in_progress: 'En revisión', general: 'General', specific: 'Específico', application: 'Postulación',
  submission: 'Envío', academic_authorization: 'Autorización académica', progress: 'Avance', closure: 'Cierre',
  draft: 'Borrador', submitted: 'Enviado', approved: 'Aprobado', rejected: 'Rechazado', authorized: 'Autorizado',
  active: 'Activo', inactive: 'Inactivo', open: 'Abierto', closed: 'Cerrado', published: 'Publicado', archived: 'Archivado',
}

const camelKey = key => String(key).replace(/_([a-z])/g, (_, letter) => letter.toUpperCase())
export const labelFor = key => {
  const normalized = camelKey(key)
  return wordLabels[normalized] || normalized.replace(/([a-z])([A-Z])/g, '$1 $2').replace(/^./, initial => initial.toUpperCase())
}

const mexicoDate = new Intl.DateTimeFormat('es-MX', {
  day: '2-digit', month: 'long', year: 'numeric', timeZone: 'America/Mexico_City',
})
const calendarDate = new Intl.DateTimeFormat('es-MX', {
  day: '2-digit', month: 'long', year: 'numeric', timeZone: 'UTC',
})
const mexicoTime = new Intl.DateTimeFormat('es-MX', {
  hour: '2-digit', minute: '2-digit', timeZone: 'America/Mexico_City',
})
function dateLabel(date, formatter) {
  const parts = Object.fromEntries(formatter.formatToParts(date).map(({ type, value }) => [type, value]))
  return parts.day + '/' + parts.month[0].toUpperCase() + parts.month.slice(1) + '/' + parts.year
}

export function badgeFor(key, value) {
  if (value == null || value === '') return null
  if (key === 'isActive' && typeof value === 'boolean') return { status: value }
  if (key === 'isVisible' && typeof value === 'boolean')
    return { type: value ? 'approved' : 'neutral', label: value ? 'Visible' : 'Oculto' }
  if (key === 'isCurrent' && typeof value === 'boolean')
    return { type: value ? 'approved' : 'neutral', label: value ? 'Vigente' : 'Histórico' }
  if (['processingStatus', 'statusName'].includes(key) && typeof value === 'string') {
    const status = value.toLowerCase()
    const type = {
      completed: 'approved', abierta: 'approved', withdrawn: 'rejected', inactiva: 'rejected',
      in_process: 'pending', programada: 'pending',
    }[status] || 'neutral'
    return { type, label: formatValue(value, key) }
  }
  return null
}

export function formatValue(value, key) {
  if (value == null || value === '') return '—'
  if (typeof value === 'boolean') return value ? 'Sí' : 'No'
  if (typeof value === 'object') return value.name || value.label || value.title || value.code || (Array.isArray(value) ? value.length : '—')
  if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}T/.test(value)) {
    const date = new Date(value)
    if (Number.isFinite(date.getTime())) return dateLabel(date, mexicoDate) + '\n' + mexicoTime.format(date) + ' (CDMX)'
  }
  if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value)) {
    const date = new Date(value + 'T00:00:00Z')
    if (Number.isFinite(date.getTime())) return dateLabel(date, calendarDate)
  }
  if (typeof value === 'number' && key.toLowerCase().includes('percentage')) return value + ' %'
  if (typeof value === 'number' && /amount|total|cost|quantity/i.test(key))
    return new Intl.NumberFormat('es-MX', { maximumFractionDigits: 6 }).format(value)
  if (key === 'action') return auditActions[value] || 'Otra operación'
  if (key === 'entitySchema') return auditAreas[value] || 'Otra área'
  if (key === 'entityTable') {
    const entity = String(value).replace(/^c_/, '')
    return auditEntities[entity] || (value.startsWith('c_') ? 'Catálogo' : 'Otro registro')
  }
  return valueLabels[value] || value
}

export function optionLabel(row) {
  const name = [row.familyName, row.givenName].filter(Boolean).join(' ')
  const title = row.researchLineName || row.organizationName || row.label || name || row.displayName || row.userDisplayName || row.researcherName || row.userName ||
    row.name || row.title || row.description || row.applicationNumber || row.referenceNumber ||
    row.studentNumber || row.orcid || row.originalFileName || row.subject
  const code = row.folio || row.referenceCode || row.studentNumber || row.applicationNumber || row.referenceNumber || row.code
  return [code === title ? '' : code, title].filter(Boolean).join(' · ') || 'Referencia sin nombre'
}

const referenceCatalogs = {
  organizationId: 'organizations', academicProgramId: 'academic-programs', academicFieldId: 'academic-fields',
  researchLineId: 'research-lines', degreeLevelId: 'degree-levels', levelId: 'academic-group-levels',
  currencyId: 'currencies', researcherRoleId: 'researcher-roles', budgetCategoryId: 'budget-categories',
  fundingSourceId: 'funding-sources', outputTypeId: 'output-types', committeeRoleId: 'committee-roles',
  outcomeId: 'review-outcomes', reviewOutcomeId: 'review-outcomes', roleId: 'roles', callTypeId: 'call-types',
  documentTypeId: 'document-types', templateId: 'document-templates', documentTemplateId: 'document-templates',
  currentDecisionStatusId: 'academic-authorization-statuses',
}

export const technicalId = key => /Id$|^id$|^(created|updated|deleted|changed|reviewed|submitted|authorized|uploaded|recorded)By$/.test(camelKey(key))

export function catalogFor(key, path = '') {
  const field = camelKey(key)
  if (field === 'reviewStatusId') return 'review-statuses'
  if (field !== 'statusId') return Object.hasOwn(referenceCatalogs, field) ? referenceCatalogs[field] : null
  if (path.includes('academic-decisions')) return 'academic-authorization-statuses'
  if (path.includes('/reviews/')) return 'review-statuses'
  if (path.startsWith('/activities/')) return 'activity-statuses'
  if (path.startsWith('/milestones/')) return 'milestone-statuses'
  if (path.startsWith('/objectives/')) return 'objective-statuses'
  if (path.startsWith('/projects/')) return 'project-statuses'
  return null
}

export function inlineReference(row, key) {
  const field = camelKey(key)
  const stem = field.replace(/Id$/, '')
  const name = row[stem + 'Name'] || row[stem + 'Label']
  if (name && (Object.hasOwn(referenceCatalogs, field) || field === 'statusId')) return name
  return row[stem + 'Folio'] || row[stem + 'Number'] || row[stem + 'Code'] || name || (field === 'statusId' ? row.name : undefined)
}

export function referenceText(row, key, path, labels = {}) {
  if (!technicalId(key)) return formatValue(row[key], key)
  if (row[key] == null) return '—'
  return inlineReference(row, key) || labels[catalogFor(key, path) + ':' + row[key]] || 'Referencia no disponible'
}
