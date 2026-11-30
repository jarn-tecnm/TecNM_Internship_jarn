import assert from 'node:assert/strict'
import test from 'node:test'
import { formValues, referenceSource, requestValues } from '../src/features/research/shared/fields.js'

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
