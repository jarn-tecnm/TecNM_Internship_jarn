<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import TecnmPagination from '@/components/common/TecnmPagination.vue'
import ResearchFields from './ResearchFields.vue'
import { filterValues, formatValue, formValues, labelFor } from './fields'
import { emptyPage, errorMessage, isCanceled, pageSize, read } from './researchApi'

const props = defineProps({
  path: String, columns: Array, filters: { type: Array, default: () => [] }, context: Object,
  revision: Number, rowLink: Function, syncQuery: Boolean, identity: { type: Function, default: row => row.id },
})
const route = useRoute()
const router = useRouter()
const queryFilters = computed(() => props.filters.filter(([, , , options]) => !options?.private))
const queryDefaults = () => Object.fromEntries(queryFilters.value.map(([key]) => [key, typeof route.query[key] === 'string' ? route.query[key] : '']))
const initialPage = () => Math.max(1, Number.parseInt(route.query.p, 10) || 1)
const filter = ref(formValues(props.filters, props.syncQuery ? queryDefaults() : {}))
const applied = ref(filterValues(props.filters, filter.value))
const page = ref(props.syncQuery ? initialPage() : 1)
const result = ref(emptyPage())
const busy = ref(false)
const error = ref('')
const retry = ref(0)
watch(() => route.query, () => {
  if (!props.syncQuery) return
  const values = queryDefaults()
  for (const [key, value] of Object.entries(values)) filter.value[key] = value
  applied.value = filterValues(props.filters, filter.value)
  page.value = initialPage()
})

async function changePage(number) {
  const query = Object.fromEntries(queryFilters.value
    .filter(([key]) => applied.value[key] !== undefined)
    .map(([key]) => [key, String(applied.value[key])]))
  if (number > 1) query.p = String(number)
  if (props.syncQuery) await router.replace({ query })
  page.value = number
}
function apply() {
  applied.value = filterValues(props.filters, filter.value)
  void changePage(1)
}
function reset() {
  filter.value = formValues(props.filters)
  apply()
}

watch([() => props.path, () => props.revision, page, applied, retry], async (_, previous, onCleanup) => {
  const controller = new AbortController()
  onCleanup(() => controller.abort())
  if (previous?.[0] !== props.path) result.value = emptyPage()
  error.value = ''
  busy.value = true
  try {
    const data = await read(props.path, { pageNumber: page.value, pageSize, ...applied.value }, controller.signal)
    if (controller.signal.aborted) return
    const next = Array.isArray(data) ? { items: data, totalCount: data.length, totalPages: 1 } : data
    if (page.value > Math.max(1, next.totalPages)) {
      void changePage(Math.max(1, next.totalPages))
      return
    }
    result.value = next
  } catch (cause) {
    if (!controller.signal.aborted && !isCanceled(cause)) error.value = errorMessage(cause)
  } finally {
    if (!controller.signal.aborted) busy.value = false
  }
}, { immediate: true })
</script>

<template>
  <form v-if="filters.length" class="research-filters" @submit.prevent="apply">
    <ResearchFields :fields="filters" :values="filter" :context="context" />
    <div class="research-actions">
      <button type="submit" class="tecnm-btn tecnm-btn-primary">Aplicar filtros</button>
      <button type="button" class="tecnm-btn tecnm-btn-secondary" @click="reset">Limpiar</button>
    </div>
  </form>
  <p v-if="busy" role="status">Consultando registros…</p>
  <p v-else-if="error" role="alert" class="tecnm-alert tecnm-alert-danger">
    {{ error }} <button type="button" class="tecnm-btn tecnm-btn-secondary" @click="retry++">Reintentar</button>
  </p>
  <template v-else>
    <p v-if="!result.items.length">{{ Object.keys(applied).length ? 'No hay resultados con estos filtros.' : 'Sin registros.' }}</p>
    <div v-else class="research-table-scroll" tabindex="0" aria-label="Resultados">
      <table class="tecnm-table research-table">
        <thead><tr>
          <th v-for="key in columns" :key="key" scope="col">{{ labelFor(key) }}</th>
          <th v-if="$slots.actions" scope="col">Acciones</th>
        </tr></thead>
        <tbody>
          <tr v-for="row in result.items" :key="identity(row)">
            <td v-for="(key, index) in columns" :key="key">
              <router-link v-if="index === 0 && rowLink?.(row)" :to="rowLink(row)">{{ formatValue(row[key] ?? row.id, key) }}</router-link>
              <span v-else>{{ formatValue(row[key], key) }}</span>
            </td>
            <td v-if="$slots.actions"><slot name="actions" :row="row" /></td>
          </tr>
        </tbody>
      </table>
    </div>
    <TecnmPagination :current-page="page" :total-pages="result.totalPages || 0" :total-count="result.totalCount || 0"
      :page-size="pageSize" @page-change="changePage" />
  </template>
</template>
