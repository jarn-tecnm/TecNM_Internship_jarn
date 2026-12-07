<script setup>
import { computed } from 'vue'
import TecnmBadge from '@/components/common/TecnmBadge.vue'
import { useReferenceLabels } from './useReferenceLabels'
import { badgeFor, formatValue, inlineReference, labelFor, referenceText, technicalId } from './fields'

const props = defineProps({ record: [Object, Array], columns: Array, path: String, context: Object, inheritedLabels: Object })
const hidden = new Set(['id', 'storageKey', 'deletedBy', 'updatedBy', 'displayOrder', 'snapshot', 'sha256'])
const loaded = useReferenceLabels(() => props.inheritedLabels ? [] : [props.record], () => props.columns,
  () => props.path, () => props.context)
const labels = computed(() => props.inheritedLabels || loaded.value)
const entries = computed(() => (props.columns || Object.keys(props.record || {}))
  .filter(key => !hidden.has(key) && props.record?.[key] != null &&
    (!technicalId(key) || inlineReference(props.record, key) ||
      referenceText(props.record, key, props.path, labels.value) !== 'Referencia no disponible'))
  .filter(key => !Object.keys(props.record || {}).some(id => technicalId(id) &&
    key !== id && [id.replace(/Id$/, '') + 'Name', id.replace(/Id$/, '') + 'Label'].includes(key) &&
    (!props.columns || props.columns.includes(id))))
  .map(key => [key, props.record[key]]))
</script>

<template>
  <p v-if="!entries.length">Sin información registrada.</p>
  <dl v-else class="research-facts">
    <div v-for="[key, value] in entries" :key="key">
      <dt>{{ labelFor(key) }}</dt>
      <dd>
        <span v-if="key === 'roles'">{{ value.map(role => role.name).join(', ') || 'Sin rol' }}</span>
        <ul v-else-if="Array.isArray(value) && value.length" class="research-fact-list">
          <li v-for="(item, index) in value" :key="item?.id || index">
            <ResearchFacts v-if="item && typeof item === 'object'" :record="item" :path="path" :context="context" :inherited-labels="labels" />
            <span v-else class="research-formatted-value">{{ formatValue(item, key) }}</span>
          </li>
        </ul>
        <ResearchFacts v-else-if="value && typeof value === 'object' && !Array.isArray(value)" :record="value" :path="path" :context="context" :inherited-labels="labels" />
        <TecnmBadge v-else-if="badgeFor(key, value)" v-bind="badgeFor(key, value)" />
        <span v-else-if="technicalId(key)">{{ referenceText(record, key, path, labels) }}</span>
        <span v-else class="research-formatted-value">{{ Array.isArray(value) ? 'Sin registros' : formatValue(value, key) }}</span>
      </dd>
    </div>
  </dl>
</template>
