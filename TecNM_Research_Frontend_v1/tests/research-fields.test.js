import assert from 'node:assert/strict'
import test from 'node:test'
import { badgeFor, formatValue, formValues, referenceSource, requestValues } from '../src/features/research/shared/fields.js'

test('project form keeps nested lead references and sends explicit nulls to clear optional values', () => {
  const fields = [
    ['title', 'Título', 'text'], ['endsOn', 'Fecha de término', 'date'],
    ['abstract', 'Resumen', 'textarea', { nullable: true }],
    ['initialLead', 'Responsable inicial', 'group'],
  ]
  const groups = { initialLead: [['researcherId', 'Investigador', 'select', { numeric: true }]] }
  const values = formValues(fields, { title: ' Proyecto ', endsOn: '2027-01-20', initialLead: { researcherId: '61' } }, groups)
  assert.deepEqual(requestValues(fields, values, groups), {
    title: 'Proyecto', endsOn: '2027-01-20', abstract: null, initialLead: { researcherId: 61 },
  })
})

test('project selectors use the current parent without opening administrative directories for researchers', () => {
  const context = { projectId: 25, initialLead: true, profile: { researcherId: 7 } }
  assert.deepEqual(referenceSource('researchers', context)?.items.map(row => row.id), [7])
  assert.equal(referenceSource('researchers', { ...context, initialLead: false }), null)
  assert.equal(referenceSource('@funding', context)?.path, '/projects/25/funding')
  assert.equal(referenceSource('calls', context)?.path, '/calls/open')
  assert.equal(referenceSource('@decision-document', context)?.valueKey, 'documentId')
  assert.equal(referenceSource('roles', { public: true }), null)
})

test('institutional date format preserves calendar dates and shows CDMX for instants', () => {
  assert.equal(formatValue('2026-11-01', 'startsOn'), '01/Noviembre/2026')
  assert.match(formatValue('2026-11-01T02:30:00Z', 'submittedAt'), /^31\/Octubre\/2026\n.*\(CDMX\)$/)
})

test('institutional badges distinguish an inactive record from a hidden record', () => {
  assert.deepEqual(badgeFor('isActive', false), { status: false })
  assert.deepEqual(badgeFor('isVisible', false), { type: 'neutral', label: 'Oculto' })
  assert.deepEqual(badgeFor('processingStatus', 'withdrawn'), { type: 'rejected', label: 'Retirado' })
})

test('visible references use catalog labels and business folios instead of internal numbers', async () => {
  const { referenceText, technicalId } = await import('../src/features/research/shared/fields.js')
  assert.equal(referenceText({ documentTypeId: 17 }, 'documentTypeId', '/documents', { 'document-types:17': 'Informe técnico' }), 'Informe técnico')
  assert.equal(referenceText({ projectId: 49, projectCode: 'PR-2026-01', projectName: 'Proyecto' }, 'projectId'), 'PR-2026-01')
  assert.equal(referenceText({ committeeId: 27 }, 'committeeId'), 'Referencia no disponible')
  assert.equal(technicalId('student_number'), false)
  assert.equal(technicalId('organization_id'), true)
})

test('research line form keeps academic field as a filter and submits the selected line', () => {
  const fields = [
    ['academicFieldId', 'Campo académico', 'select', { numeric: true, uiOnly: true }],
    ['researchLineId', 'Línea de investigación', 'select', { numeric: true }],
  ]
  assert.equal(referenceSource('academic-fields', {})?.path, '/reference-data/academic-fields/options')
  assert.deepEqual(requestValues(fields, { academicFieldId: '5', researchLineId: '19' }), { researchLineId: 19 })
})
