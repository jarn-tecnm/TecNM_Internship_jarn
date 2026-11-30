<script setup>
import { computed } from 'vue'
import TecnmBadge from '@/components/common/TecnmBadge.vue'
import { badgeFor, formatValue, labelFor } from './fields'

const props = defineProps({ record: [Object, Array], columns: Array })
const hidden = new Set(['storageKey', 'deletedBy', 'updatedBy', 'displayOrder', 'snapshot', 'sha256'])
const entries = computed(() => (props.columns || Object.keys(props.record || {}))
  .filter(key => !hidden.has(key) && props.record?.[key] != null)
  .map(key => [key, props.record[key]]))
</script>

<template>
  <p v-if="!entries.length">Sin información registrada.</p>
  <dl v-else class="research-facts">
    <div v-for="[key, value] in entries" :key="key">
      <dt>{{ labelFor(key) }}</dt>
      <dd>
        <ul v-if="Array.isArray(value) && value.length" class="research-fact-list">
          <li v-for="(item, index) in value" :key="item?.id || index">
            <ResearchFacts v-if="item && typeof item === 'object'" :record="item" />
            <span v-else>{{ formatValue(item, key) }}</span>
          </li>
        </ul>
        <ResearchFacts v-else-if="value && typeof value === 'object' && !Array.isArray(value)" :record="value" />
        <TecnmBadge v-else-if="badgeFor(key, value)" v-bind="badgeFor(key, value)" />
        <span v-else>{{ Array.isArray(value) ? 'Sin registros' : formatValue(value, key) }}</span>
      </dd>
    </div>
  </dl>
</template>
