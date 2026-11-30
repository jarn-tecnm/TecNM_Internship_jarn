import { ref, watch } from 'vue'
import { read } from './researchApi'
import { catalogFor, inlineReference, technicalId } from './fields'

export function useReferenceLabels(records, columns, path, context) {
  const labels = ref({})
  watch([records, columns, path], async ([data, fields, route], _, onCleanup) => {
    labels.value = {}
    if (context()?.public) return
    const pending = new Map()
    function collect(row, keys) {
      for (const key of keys || Object.keys(row)) {
        const value = row[key]
        if (value && typeof value === 'object') {
          for (const child of Array.isArray(value) ? value : [value])
            if (child && typeof child === 'object') collect(child)
        } else if (technicalId(key) && value != null && !inlineReference(row, key)) {
          const catalog = catalogFor(key, route)
          if (!catalog) continue
          if (!pending.has(catalog)) pending.set(catalog, new Set())
          pending.get(catalog).add(value)
        }
      }
    }
    for (const row of data) if (row) collect(row, fields)
    const controller = new AbortController()
    onCleanup(() => controller.abort())
    const requests = []
    for (const [catalog, ids] of pending) {
      const list = [...ids]
      for (let start = 0; start < list.length; start += 100) {
        const query = new URLSearchParams(list.slice(start, start + 100).map(id => ['ids', String(id)]))
        requests.push(read('/reference-data/' + catalog + '/labels', query, controller.signal)
          .then(items => items.map(item => [catalog + ':' + item.id, item.label])))
      }
    }
    const results = await Promise.allSettled(requests)
    if (!controller.signal.aborted) labels.value = Object.fromEntries(results.flatMap(r => r.status === 'fulfilled' ? r.value : []))
  }, { immediate: true })
  return labels
}
