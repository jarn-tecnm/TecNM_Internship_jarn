<script setup>
import ResearchAction from '@/components/common/ResearchAction.vue'
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useConfirm } from '@/composables/useConfirm'
import ResearchForm from '../shared/ResearchForm.vue'
import ResearchTable from '../shared/ResearchTable.vue'
import { choice, reference, search } from '../shared/resources'
import { errorMessage, read, uncertain, write } from '../shared/researchApi'

const route = useRoute()
const { confirm } = useConfirm()
const definitions = ref([])
const loading = ref(true)
const loadError = ref('')
const operationError = ref('')
const notice = ref('')
const editor = ref(null)
const busy = ref(false)
const revision = ref(0)
const refetch = ref(0)
const context = { admin: true }
const columns = ['displayOrder', 'code', 'name', 'isActive']
const filters = [search, choice('isActive', 'Estado', { true: 'Activos', false: 'Inactivos' })]
const nameField = ['name', 'Nombre', 'text', { required: true, maxLength: 250 }]
const current = computed(() => definitions.value.find(item => item.key === route.params.catalog))
const endpoint = computed(() => current.value ? '/catalogs/' + current.value.key : '')
let mutation

const groups = computed(() => {
  const byGroup = new Map()
  for (const item of definitions.value) {
    if (!byGroup.has(item.group)) byGroup.set(item.group, [])
    byGroup.get(item.group).push(item)
  }
  return [...byGroup]
})

watch(refetch, async (_, __, onCleanup) => {
  const controller = new AbortController()
  onCleanup(() => controller.abort())
  loading.value = true
  loadError.value = ''
  try {
    const data = await read('/catalogs', undefined, controller.signal)
    if (!controller.signal.aborted) definitions.value = data
  } catch (cause) {
    if (!controller.signal.aborted) loadError.value = errorMessage(cause)
  } finally {
    if (!controller.signal.aborted) loading.value = false
  }
}, { immediate: true })

watch(() => route.params.catalog, () => {
  mutation?.abort()
  busy.value = false
  editor.value = null
  operationError.value = ''
  notice.value = ''
})
onBeforeUnmount(() => mutation?.abort())

function presentationFields() {
  return [
    ['displayOrder', 'Orden', 'number', { required: true, numeric: true, min: 0, max: 2147483647, defaultValue: 0 }],
    ['code', 'Código', 'text', { required: true, maxLength: current.value.codeLength ?? 80 }],
    nameField,
  ]
}

function create() {
  const definition = current.value
  const fields = presentationFields()
  if (definition.reference) {
    const related = definition.reference
    fields.push(reference('relatedId', related.label, related.catalog, { required: related.required }))
  }
  if (definition.hasCountry)
    fields.push(['countryCode', 'Código de país (2 letras)', 'text', { required: true, maxLength: 2, defaultValue: 'MX' }])
  editor.value = {
    title: 'Agregar registro', method: 'post', path: endpoint.value, fields, row: {},
  }
}
function edit(row) {
  editor.value = {
    title: 'Editar registro', method: 'put', path: endpoint.value + '/' + row.id, fields: presentationFields(), row,
  }
}
function saved() {
  notice.value = editor.value.method === 'post' ? 'Registro agregado.' : 'Cambios guardados.'
  operationError.value = ''
  editor.value = null
  revision.value++
}

async function deactivate(row) {
  const path = endpoint.value
  busy.value = true
  operationError.value = ''
  notice.value = ''
  try {
    const agreed = await confirm({
      title: 'Desactivar registro',
      message: `¿Desactivar «${row.name}»? El registro se conserva en el historial.`,
      okText: 'Desactivar',
    })
    if (!agreed || path !== endpoint.value) return

    const controller = new AbortController()
    mutation = controller
    try {
      await write('patch', path + '/' + row.id + '/deactivate', undefined, controller.signal)
      if (controller.signal.aborted) return
      notice.value = 'Registro desactivado.'
      revision.value++
    } catch (cause) {
      if (controller.signal.aborted) return
      operationError.value = uncertain(cause)
        ? 'Revisa el estado actualizado antes de volver a intentar la desactivación.'
        : errorMessage(cause)
      revision.value++
    }
  } finally {
    if (path === endpoint.value) busy.value = false
  }
}
</script>

<template>
  <div class="research-page">
    <header class="tecnm-actions-bar">
      <div>
        <router-link v-if="route.params.catalog" to="/gestion/catalogos" class="research-back">Catálogos</router-link>
        <h1 class="tecnm-page-title">{{ current?.name || 'Catálogos' }}</h1>
      </div>
      <ResearchAction icon="add" label="Agregar registro" v-if="current" type="button" class="tecnm-btn tecnm-btn-primary" :disabled="busy" @click="create" />
    </header>
    <p v-if="loading" role="status">Consultando catálogos…</p>
    <p v-else-if="loadError" role="alert" class="tecnm-alert tecnm-alert-danger">
      {{ loadError }} <ResearchAction icon="reset" label="Reintentar" class="tecnm-btn tecnm-btn-secondary tecnm-btn-sm" type="button" @click="refetch++" />
    </p>
    <p v-else-if="route.params.catalog && !current" role="status">Catálogo no disponible.</p>
    <template v-else-if="current">
      <p v-if="operationError" class="tecnm-alert tecnm-alert-danger" role="alert">{{ operationError }}</p>
      <p v-if="notice" class="tecnm-alert tecnm-alert-success" role="status">{{ notice }}</p>
      <ResearchTable :key="current.key" :path="endpoint" :columns="columns" :filters="filters" :context="context"
        :revision="revision" sync-query>
        <template #actions="{ row }">
          <ResearchAction icon="edit" label="Editar registro" type="button" class="tecnm-btn tecnm-btn-secondary tecnm-btn-sm" :disabled="busy" @click="edit(row)" />
          <ResearchAction icon="remove" label="Desactivar" v-if="row.canDeactivate" type="button" class="tecnm-btn tecnm-btn-danger tecnm-btn-sm"
            :disabled="busy" @click="deactivate(row)" />
        </template>
      </ResearchTable>
      <ResearchForm v-if="editor" v-bind="editor" :context="context" dialog
        @saved="saved" @cancel="editor = null" @verify="revision++" />
    </template>
    <section v-for="[group, items] in groups" v-else :key="group" class="tecnm-card research-list-card">
      <div class="tecnm-card-body">
        <h2 class="tecnm-card-title">{{ group }}</h2>
        <nav class="research-section-nav" :aria-label="group">
          <router-link v-for="item in items" :key="item.key" :to="'/gestion/catalogos/' + item.key">{{ item.name }}</router-link>
        </nav>
      </div>
    </section>
  </div>
</template>
