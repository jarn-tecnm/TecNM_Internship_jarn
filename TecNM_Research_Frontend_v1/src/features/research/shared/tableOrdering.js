import { formatValue, referenceText, technicalId } from './fields.js'

const spanish = new Intl.Collator('es-MX', { numeric: true, sensitivity: 'base' })
const datePattern = /^\d{4}-\d{2}-\d{2}(?:T|$)/

export function needsDisplayOrdering(key) {
  return technicalId(key) || ['roles', 'action', 'entitySchema', 'entityTable', 'processingStatus', 'objectiveType', 'workflowStage'].includes(key)
}

function valueFor(row, key, path, labels) {
  const value = row[key]
  if (value == null || value === '') return null
  if (key === 'roles') return value.map(role => role.name).join(', ')
  if (technicalId(key)) return referenceText(row, key, path, labels)
  if (typeof value === 'string' && datePattern.test(value)) {
    const time = Date.parse(value)
    if (Number.isFinite(time)) return time
  }
  if (typeof value === 'object') return formatValue(value, key)
  return needsDisplayOrdering(key) ? formatValue(value, key) : value
}

export function orderRows(rows, key, descending, path, labels = {}) {
  const sign = descending ? -1 : 1
  return rows.map(row => ({ row, value: valueFor(row, key, path, labels) }))
    .sort(({ value: left }, { value: right }) => {
      if (left == null || right == null) return Number(left == null) - Number(right == null)
      if (typeof left === 'number' && typeof right === 'number') return sign * (left - right)
      if (typeof left === 'boolean' && typeof right === 'boolean') return sign * (Number(left) - Number(right))
      return sign * spanish.compare(String(left), String(right))
    }).map(item => item.row)
}
