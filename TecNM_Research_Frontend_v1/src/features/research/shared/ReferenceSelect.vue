<script setup>
import ResearchAction from '@/components/common/ResearchAction.vue'
import { computed, ref, watch } from 'vue'
import { formatValue, optionLabel, referenceSource } from './fields'
import { errorMessage, isCanceled, read } from './researchApi'

const props = defineProps({
  modelValue: [String, Number], id: String, source: String, context: Object,
  choices: Object, optionParams: Object, required: Boolean, invalid: Boolean, description: String,
})
const emit = defineEmits(['update:modelValue'])
const source = computed(() => props.source ? referenceSource(props.source, props.context || {}) : null)
const query = ref('')
const term = ref('')
const page = ref(1)
const more = ref(false)
const loading = ref(false)
const error = ref('')
const options = ref([])
const known = ref({})

watch([source, term, page], async ([config, search, number], previous, onCleanup) => {
  if (config !== previous?.[0]) known.value = {}
  if (number === 1) options.value = []
  error.value = ''
  more.value = false
  if (!config?.path) {
    options.value = config?.items || []
    loading.value = false
    return
  }
  const controller = new AbortController()
  onCleanup(() => controller.abort())
  loading.value = true
  try {
    const data = await read(config.path, { search: search || undefined, pageNumber: number, pageSize: 30, ...config.params, ...props.optionParams }, controller.signal)
    if (controller.signal.aborted) return
    const items = (Array.isArray(data) ? data : data?.items || [])
      .filter(row => row.isActive !== false && !row.deletedAt && (!config.excludedCode || (row.systemCode ?? row.code) !== config.excludedCode))
      .map(row => config.valueKey ? { ...row, id: row[config.valueKey] } : row)
    options.value = [...new Map([...(number === 1 ? [] : options.value), ...items].map(row => [row.id, row])).values()]
    for (const row of items) known.value[String(row.id)] = row
    more.value = Boolean(data?.hasNextPage)
  } catch (cause) {
    if (!controller.signal.aborted && !isCanceled(cause)) error.value = errorMessage(cause)
  } finally {
    if (!controller.signal.aborted) loading.value = false
  }
}, { immediate: true })

const pinned = computed(() => props.modelValue !== '' && props.modelValue != null &&
  !options.value.some(row => String(row.id) === String(props.modelValue)))
const historicalLabel = ref('')
watch([() => props.modelValue, () => props.source, pinned], async ([id, catalog, missing], _, onCleanup) => {
  historicalLabel.value = ''
  if (!missing || !catalog || !source.value?.path?.startsWith('/reference-data/')) return
  const controller = new AbortController()
  onCleanup(() => controller.abort())
  try {
    const rows = await read('/reference-data/' + catalog + '/labels', new URLSearchParams({ ids: id }), controller.signal)
    if (!controller.signal.aborted) historicalLabel.value = rows[0]?.label || ''
  } catch { /* Una referencia histórica conserva su valor interno. */ }
}, { immediate: true })
const displayLabel = row => (source.value?.path?.includes('reference-data/') ||
  ['call-types', 'document-types'].includes(props.source)) ? (row.label || row.name || optionLabel(row)) : optionLabel(row)
const knownLabel = computed(() => {
  const knownRow = known.value[String(props.modelValue)]
  return knownRow ? displayLabel(knownRow) : historicalLabel.value || 'Referencia actual'
})
function searchOptions() {
  page.value = 1
  term.value = query.value.trim()
}
const selectedDeadline = computed(() => known.value[String(props.modelValue)]?.closesAt)
</script>

<template>
  <select class="tecnm-form-control" :id="id" :value="modelValue" :required="required" :disabled="Boolean(props.source && !source)"
    :aria-invalid="invalid || undefined" :aria-describedby="description" @change="emit('update:modelValue', $event.target.value)">
    <option value="">{{ required ? 'Seleccionar' : 'Sin selección' }}</option>
    <template v-if="choices">
      <option v-for="(label, value) in choices" :key="value" :value="value">{{ label }}</option>
    </template>
    <template v-else>
      <option v-if="pinned" :value="modelValue">{{ knownLabel }}</option>
      <option v-for="row in options" :key="row.id" :value="row.id">
        {{ displayLabel(row) }}
      </option>
    </template>
  </select>
  <small v-if="selectedDeadline">Cierre
    <time class="research-formatted-value research-expiration" :datetime="selectedDeadline">{{ formatValue(selectedDeadline, 'closesAt') }}</time>
  </small>
  <div v-if="source?.path && !source.path.endsWith('/options') || source?.path?.startsWith('/reference-data/')"
    class="research-option-search">
    <label class="research-reference-search">
      <span class="tecnm-field-label">Buscar opciones</span>
      <input class="tecnm-form-control" v-model="query" type="search" placeholder="Buscar por palabra" @keydown.enter.prevent="searchOptions">
    </label>
    <ResearchAction icon="search" label="Buscar" type="button" class="tecnm-btn tecnm-btn-secondary tecnm-btn-sm" @click="searchOptions" />
    <ResearchAction icon="next" label="Más opciones" v-if="more" type="button" class="tecnm-btn tecnm-btn-secondary tecnm-btn-sm" @click="page++" />
  </div>
  <small v-if="props.source && !source">Este selector requiere una lectura autorizada para tu cuenta.</small>
  <small v-else-if="loading" role="status">Cargando opciones…</small>
  <small v-else-if="error" role="alert">{{ error }}</small>
  <small v-else-if="source && options.length === 0">Sin opciones disponibles.</small>
</template>
