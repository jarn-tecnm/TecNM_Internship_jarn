<script setup>
import ResearchAction from '@/components/common/ResearchAction.vue'
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import TecnmBadge from '@/components/common/TecnmBadge.vue'
import TecnmTableToolbar from '@/components/common/TecnmTableToolbar.vue'
import TecnmPagination from '@/components/common/TecnmPagination.vue'
import { useReferenceLabels } from './useReferenceLabels'
import ResearchFields from './ResearchFields.vue'
import { badgeFor, filterValues, formValues, labelFor, referenceText } from './fields'
import { emptyPage, errorMessage, isCanceled, pageSize, read } from './researchApi'

const props = defineProps({
  path: String, columns: Array, filters: { type: Array, default: () => [] }, context: Object,
  revision: Number, rowLink: Function, syncQuery: Boolean, identity: { type: Function, default: row => row.id },
})
const route = useRoute()
const router = useRouter()
const hasSearch = computed(() => props.filters.some(([key]) => key === 'search'))
const extraFilters = computed(() => props.filters.filter(([key]) => key !== 'search'))
const queryFilters = computed(() => props.filters.filter(([, , , options]) => !options?.private))
const queryDefaults = () => Object.fromEntries(queryFilters.value.map(([key]) => [key, typeof route.query[key] === 'string' ? route.query[key] : '']))
const initialPage = () => Math.max(1, Number.parseInt(route.query.p, 10) || 1)
const filter = ref(formValues(props.filters, props.syncQuery ? queryDefaults() : {}))
const applied = ref(filterValues(props.filters, filter.value))
const page = ref(props.syncQuery ? initialPage() : 1)
const result = ref(emptyPage())
const labels = useReferenceLabels(() => result.value.items, () => props.columns, () => props.path, () => props.context)
const cellText = (row, key) => key === 'roles'
  ? (row.roles?.map(role => role.name).join(', ') || 'Sin rol')
  : referenceText(row, key, props.path, labels.value)
const busy = ref(false)
const error = ref('')
const retry = ref(0)
watch(() => route.query, () => {
  if (!props.syncQuery) return
  const values = formValues(queryFilters.value, queryDefaults())
  for (const [key, value] of Object.entries(values)) filter.value[key] = value
  applied.value = filterValues(props.filters, filter.value)
  page.value = initialPage()
})

async function changePage(number) {
  const query = { ...route.query }
  for (const [key] of queryFilters.value) delete query[key]
  delete query.p
  Object.assign(query, Object.fromEntries(queryFilters.value
    .filter(([key]) => applied.value[key] !== undefined)
    .map(([key]) => [key, String(applied.value[key])])))
  if (number > 1) query.p = String(number)
  if (props.syncQuery) await router.replace({ query })
  page.value = number
}
function search(term) {
  filter.value.search = term
  applied.value = { ...applied.value }
  if (term) applied.value.search = term
  else delete applied.value.search
  void changePage(1)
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
  <section class="tecnm-card research-list-card">
    <form v-if="filters.length" @submit.prevent="apply">
      <TecnmTableToolbar v-model="filter.search" :show-search="hasSearch" @search="search">
        <template v-if="extraFilters.length" #filters>
          <ResearchFields :fields="extraFilters" :values="filter" :context="context" />
        </template>
        <template #actions>
          <ResearchAction icon="filter" label="Aplicar filtros" v-if="extraFilters.length" type="submit" class="tecnm-btn tecnm-btn-primary tecnm-btn-sm" />
          <ResearchAction icon="reset" label="Limpiar" type="button" class="tecnm-btn tecnm-btn-secondary tecnm-btn-sm" @click="reset" />
        </template>
      </TecnmTableToolbar>
    </form>
    <div class="tecnm-card-body">
      <p v-if="error" role="alert" class="tecnm-alert tecnm-alert-danger">
        {{ error }} <ResearchAction icon="reset" label="Reintentar" type="button" class="tecnm-btn tecnm-btn-secondary tecnm-btn-sm" @click="retry++" />
      </p>
      <div v-else class="tecnm-table-responsive" tabindex="0" aria-label="Resultados" :aria-busy="busy">
        <table class="tecnm-table tecnm-table-striped research-table">
          <thead><tr>
            <th v-for="key in columns" :key="key" scope="col">{{ labelFor(key) }}</th>
            <th v-if="rowLink || $slots.actions" scope="col">Acciones</th>
          </tr></thead>
          <tbody>
            <tr v-if="busy || !result.items.length">
              <td :colspan="columns.length + (rowLink || $slots.actions ? 1 : 0)" class="tecnm-table-empty">
                <span role="status">{{ busy ? 'Consultando registros…' : Object.keys(applied).length ? 'No hay resultados con estos filtros.' : 'Sin registros.' }}</span>
              </td>
            </tr>
            <tr v-else v-for="row in result.items" :key="identity(row)">
              <td v-for="(key, index) in columns" :key="key">
                <router-link class="research-formatted-value" v-if="index === 0 && rowLink?.(row)" :to="rowLink(row)">{{ cellText(row, key) }}</router-link>
                <TecnmBadge v-else-if="badgeFor(key, row[key])" v-bind="badgeFor(key, row[key])" />
                <span v-else class="research-formatted-value">{{ cellText(row, key) }}</span>
              </td>
              <td v-if="rowLink || $slots.actions">
                <div class="tecnm-row-actions research-row-actions">
                  <ResearchAction icon="detail" label="Ver detalle" v-if="rowLink?.(row)" :to="rowLink(row)" class="tecnm-btn tecnm-btn-secondary tecnm-btn-sm" />
                  <slot name="actions" :row="row" />
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
      <TecnmPagination v-if="!busy && !error" :current-page="page" :total-pages="result.totalPages || 0"
        :total-count="result.totalCount || 0" :page-size="pageSize" @page-change="changePage" />
    </div>
  </section>
</template>
