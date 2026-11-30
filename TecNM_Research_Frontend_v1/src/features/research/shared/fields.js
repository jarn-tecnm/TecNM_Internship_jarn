export const boolChoices = { true: 'Sí', false: 'No' }

const catalogs = new Set([
  'organizations', 'academic-programs', 'research-lines', 'degree-levels', 'academic-group-levels',
  'currencies', 'researcher-roles', 'project-statuses', 'objective-statuses', 'milestone-statuses',
  'activity-statuses', 'budget-categories', 'funding-sources', 'output-types', 'committee-roles',
  'review-statuses', 'review-outcomes', 'academic-authorization-statuses', 'roles',
])
const adminSources = new Set(['users', 'researchers', 'students', 'academic-groups', 'committees'])
const types = { 'call-types': '/call-types/options', 'document-types': '/document-types/options' }

export function referenceSource(source, context) {
  const { admin, projectId, committeeId, permittedTypes, initialLead, profile } = context
  if (context.public) return null
  if (source === 'researchers' && !admin && initialLead) return profile?.researcherId
    ? { items: [{ id: profile.researcherId, label: 'Mi perfil de investigador' }] }
    : { items: [] }
  if (adminSources.has(source)) return admin ? { path: '/' + source } : null
  if (source === '@decision-document' && projectId) return {
    path: '/projects/' + projectId + '/documents', valueKey: 'documentId',
    params: context.decisionDocumentTypeId ? { documentTypeId: context.decisionDocumentTypeId } : undefined,
  }
  if (source === 'document-types' && !admin) return permittedTypes ? { items: permittedTypes } : null
  if (source === 'calls') return { path: admin ? '/calls/options' : '/calls/open' }
  if (types[source]) return { path: types[source] }
  if (catalogs.has(source)) return {
    path: '/reference-data/' + source + '/options',
    excludedCode: source === 'roles' ? 'administrator' : source === 'review-statuses' && context.editing ? 'completed' : undefined,
  }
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

export function formValues(fields, row = {}, groups = {}) {
  return Object.fromEntries(fields.map(([key, , type, opts = {}]) => {
    const value = row[key]
    if (type === 'group') return [key, formValues(groups[key], value || {})]
    if (type === 'datetime-local') return [key, value ? localTime(value) : '']
    return [key, value ?? opts.defaultValue ?? (type === 'checkbox' ? false : '')]
  }))
}

export function requestValues(fields, values, groups = {}) {
  const body = {}
  for (const [key, , type, opts = {}] of fields) {
    const value = values[key]
    if (type === 'group') body[key] = requestValues(groups[key], value, groups)
    else if (value === '' || value == null) {
      // Los campos opcionales del PUT deben poder limpiarse.
      if (opts.nullable) body[key] = null
    } else if (type === 'datetime-local') body[key] = new Date(value).toISOString()
    else if (opts.numeric) body[key] = Number(value)
    else body[key] = typeof value === 'string' ? value.trim() : value
  }
  return body
}

export function filterValues(fields, values) {
  return requestValues(fields, values)
}

const datetimeFields = /(?:At|^from$|^to$)$/
const wordLabels = {
  id: 'Identificador', title: 'Título', name: 'Nombre', code: 'Código', label: 'Nombre', description: 'Descripción',
  referenceCode: 'Código de referencia', organizationName: 'Organización',
  givenName: 'Nombre', familyName: 'Apellidos', displayName: 'Nombre', email: 'Correo', institutionName: 'Institución',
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
  researcherRoleId: 'Rol en el proyecto', outputTypeId: 'Tipo de producto', currencyId: 'Moneda', budgetCategoryId: 'Rubro',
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
}
const valueLabels = {
  in_process: 'En proceso', completed: 'Completado', withdrawn: 'Retirado', pending: 'Pendiente',
  in_progress: 'En revisión', general: 'General', specific: 'Específico', application: 'Postulación',
  submission: 'Envío', academic_authorization: 'Autorización académica', progress: 'Avance', closure: 'Cierre',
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
  if (typeof value === 'string' && datetimeFields.test(camelKey(key)) && /^\d{4}-\d{2}-\d{2}T/.test(value)) {
    const date = new Date(value)
    if (Number.isFinite(date.getTime())) return dateLabel(date, mexicoDate) + ' · ' + mexicoTime.format(date) + ' (CDMX)'
  }
  if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value)) {
    const date = new Date(value + 'T00:00:00Z')
    if (Number.isFinite(date.getTime())) return dateLabel(date, calendarDate)
  }
  if (typeof value === 'number' && key.toLowerCase().includes('percentage')) return value + ' %'
  if (typeof value === 'number' && /amount|total|cost|quantity/i.test(key))
    return new Intl.NumberFormat('es-MX', { maximumFractionDigits: 6 }).format(value)
  return valueLabels[value] || value
}

export function optionLabel(row) {
  const name = [row.givenName, row.familyName].filter(Boolean).join(' ')
  const title = row.label || row.displayName || row.userDisplayName || row.researcherName || row.userName ||
    row.name || name || (row.userId && 'Usuario ' + row.userId) || row.title || row.description || row.applicationNumber || row.referenceNumber ||
    row.studentNumber || row.orcid || row.originalFileName || row.subject
  const code = row.code || row.referenceCode
  return [code === title ? '' : code, title].filter(Boolean).join(' · ') || 'Registro ' + row.id
}
