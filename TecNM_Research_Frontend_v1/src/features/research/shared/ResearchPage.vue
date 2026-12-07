<script setup>
import ResearchAction from '@/components/common/ResearchAction.vue'
import { computed, nextTick, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useConfirm } from '@/composables/useConfirm'
import { useAuthStore } from '@/stores/auth'
import { byKey } from '../resources'
import ProjectReports from '../operations/ProjectReports.vue'
import TemplateVersions from '../operations/TemplateVersions.vue'
import DocumentSection from './DocumentSection.vue'
import DownloadButton from './DownloadButton.vue'
import ResearchFacts from './ResearchFacts.vue'
import ResearchForm from './ResearchForm.vue'
import ResearchRead from './ResearchRead.vue'
import ResearchTable from './ResearchTable.vue'
import { optionLabel, referenceSource } from './fields'
import { access, allows, canChange, fill, includeDeleted, itemPath, recordApi, visibleLinks } from './resources'
import { errorMessage, isCanceled, read, uncertain, write } from './researchApi'

const props = defineProps({ config: Object, mode: String })
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const { confirm } = useConfirm()
const project = ref(null)
const profile = ref(null)
const submission = ref(null)
const record = ref(null)
const related = ref(null)
const decisionDocumentTypeId = ref(null)
const snapshotProcessingStatus = ref(null)
const frozenApplications = ref([])
const applicationsChecked = ref(false)
const editor = ref(null)
const selected = ref(null)
const actionError = ref('')
const notice = ref('')
const running = ref(false)
const revision = ref(0)
const detailLoading = ref(false)
const detailsError = ref('')
const heading = ref(null)
const controller = new AbortController()
onBeforeUnmount(() => controller.abort())

const params = computed(() => ({
  ...route.params,
  projectId: route.params.projectId || submission.value?.projectId || (props.config.key === 'assignment' ? route.query.proyecto : undefined),
}))
const idKey = computed(() => props.config.idKey || 'id')
const detail = computed(() => props.mode === 'detail')
const fullApi = computed(() => fill(detail.value ? recordApi(props.config) : props.config.api, params.value))
const parentConfig = computed(() => byKey[props.config.parent])
const back = computed(() => {
  if (detail.value || props.mode === 'create') {
    if (props.config.key === 'assignment') return fill(props.config.path, params.value) + (params.value.projectId ? '?proyecto=' + params.value.projectId : '')
    if (['researchers', 'students'].includes(props.config.key) && !auth.isAdmin) return '/perfil'
    return fill(props.config.path, params.value)
  }
  const parent = parentConfig.value
  if (!parent) return ''
  const parentId = params.value[parent.idKey || 'id']
  return fill(parentId && parent.record ? itemPath(parent) : parent.path, params.value)
})
const userCapabilities = ref(null)
const context = computed(() => {
  const projectLead = auth.isAdmin || (profile.value?.researcherId != null &&
    String(profile.value.researcherId) === String(project.value?.lead?.researcherId))
  return {
    userCapabilities: userCapabilities.value, auth, admin: auth.isAdmin, public: Boolean(props.config.public), initialLead: props.mode === 'create',
    projectId: params.value.projectId, project: project.value, profile: profile.value, params: params.value,
    projectLead, projectWritable: projectLead && (auth.isAdmin || auth.hasPermission('projects.edit')),
    decisionDocumentTypeId: decisionDocumentTypeId.value, committeeId: submission.value?.committeeId, submission: submission.value, snapshotProcessingStatus: snapshotProcessingStatus.value,
  }
})
const editable = computed(() => canChange(props.config, context.value))
const linkOptions = computed(() => visibleLinks(props.config.links, params.value, auth)
  .filter(link => !link.financial || auth.isAdmin || activeFinanceMember.value))
const rowEditable = row => editable.value &&
  !(props.config.key === 'applications' && (!applicationsChecked.value || frozenApplications.value.includes(row.id))) &&
  (!props.config.rowWritable || props.config.rowWritable(row, context.value))
const sourceAvailable = ([, , type, options]) => type !== 'select' || !options?.source || referenceSource(options.source, context.value)
const availableFilters = computed(() => (props.config.filters || []).filter(field =>
  (field[0] !== 'includeDeleted' || auth.isAdmin) && sourceAvailable(field)))
const filters = computed(() => props.config.restore && auth.isAdmin && !availableFilters.value.some(([key]) => key === 'includeDeleted')
  ? [...availableFilters.value, includeDeleted] : availableFilters.value)
const hasEditor = computed(() => Boolean(editor.value))
const changeLifecycle = row => rowEditable(row) && (!props.config.adminLifecycle || auth.isAdmin)
const canRemove = row => changeLifecycle(row) && allows(auth, props.config.removeScope)
const activeFinanceMember = ref(false)
const canCreate = computed(() => {
  if (!props.config.create) return false
  if (props.config.createScope) return allows(auth, props.config.createScope)
  return editable.value && (!props.config.mayCreate || props.config.mayCreate(context.value)) &&
    (props.config.fields || []).every(field => !field[3]?.required || sourceAvailable(field))
})
const actions = computed(() => (props.config.actions || []).filter(action => {
  if (props.config.record && !detail.value) return false
  if (!editable.value && !(props.config.key === 'submissions' && auth.isAdmin && action.body?.processingStatus === 'completed')) return false
  if (detail.value && !rowEditable(record.value || {}) && !(props.config.key === 'submissions' && auth.isAdmin && action.body?.processingStatus === 'completed')) return false
  return !action.when || action.when(record.value || {}, context.value)
}))

if (['users', 'user-roles'].includes(props.config.key)) {
  void read('/users/capabilities', {}, controller.signal)
    .then(value => { userCapabilities.value = value })
    .catch(() => {})
}

watch(() => route.path, async () => {
  await nextTick()
  heading.value?.focus()
}, { immediate: true })

async function readPages(path, params, signal, test) {
  let pageNumber = 1
  let data
  do {
    data = await read(path, { ...params, pageNumber: pageNumber++, pageSize: 100 }, signal)
    if (test) {
      const match = data.items.find(test)
      if (match) return match
    } else {
      frozenApplications.value.push(...data.items.map(row => row.applicationId).filter(id => id != null))
    }
  } while (data.hasNextPage)
  return null
}

async function loadContext(signal) {
  const options = []
  const projectId = route.params.projectId
  if ((projectId || props.mode === 'create' || props.config.manage === 'researcher-profile') && !props.config.public && !auth.isAdmin)
    options.push((async () => {
      const data = await read('/profiles/me', null, signal)
      if (!signal.aborted) profile.value = data
      if (props.config.key === 'projects' && detail.value && data.researcherId) {
        const members = await read('/projects/' + projectId + '/researchers', { researcherId: data.researcherId, pageSize: 100 }, signal)
        const today = new Date().toISOString().slice(0, 10)
        if (!signal.aborted) activeFinanceMember.value = members.items.some(member => member.isActive &&
          member.researcherId === data.researcherId && member.startsOn <= today && (!member.endsOn || member.endsOn >= today))
      }
    })())
  if (projectId && !props.config.public && ['project', 'submit'].includes(props.config.manage))
    options.push(read('/projects/' + projectId, null, signal).then(data => { if (!signal.aborted) project.value = data }))
  if (props.config.key === 'assignment' && route.params.submissionId) {
    options.push((async () => {
      const id = route.params.submissionId
      const snapshot = await read('/submissions/' + id + '/snapshot', null, signal)
      const projectId = snapshot.project?.id
      if (projectId) {
        const data = await read('/projects/' + projectId + '/submissions/' + id, null, signal)
        if (!signal.aborted) submission.value = data
      }
    })())
  }
  if (detail.value && props.config.key === 'reviews') {
    options.push(readPages('/reviews/assigned', {}, signal, row => String(row.id) === String(route.params.reviewId))
      .then(data => { if (!signal.aborted) snapshotProcessingStatus.value = data?.processingStatus }))
  }
  if (props.config.key === 'applications' && projectId) {
    applicationsChecked.value = false
    frozenApplications.value = []
    options.push(readPages('/projects/' + projectId + '/submissions', {}, signal).then(() => {
      if (!signal.aborted) applicationsChecked.value = true
    }))
    if (detail.value && record.value?.callId) {
      const path = auth.isAdmin ? '/calls/' : '/public/calls/'
      options.push(read(path + record.value.callId, null, signal).then(data => { if (!signal.aborted) related.value = data }))
    }
  }
  if (detail.value && props.config.key === 'decisions' && auth.isAdmin) {
    options.push(read('/document-types/options', null, signal).then(data => {
      if (!signal.aborted) decisionDocumentTypeId.value = data.find(row => row.code === 'academic_authorization')?.id
    }))
  }
  await Promise.allSettled(options)
}

watch(revision, async (_, __, onCleanup) => {
  const request = new AbortController()
  onCleanup(() => request.abort())
  const { signal } = request
  if (detail.value) {
    detailLoading.value = !record.value
    detailsError.value = ''
    try {
      const data = await read(fullApi.value, null, signal)
      if (!signal.aborted) {
        record.value = props.config.unwrap ? data[props.config.unwrap] : data
      }
    } catch (cause) {
      if (!signal.aborted && !isCanceled(cause)) detailsError.value = errorMessage(cause)
    } finally {
      if (!signal.aborted) detailLoading.value = false
    }
  }
  if (!signal.aborted) await loadContext(signal)
}, { immediate: true })

function rowPath(row) {
  if (!props.config.record || row.deletedAt) return ''
  const path = fill(itemPath(props.config), {
    ...params.value, ...props.config.rowParams?.(row), [idKey.value]: row.id,
  })
  return props.config.key === 'assignment' && params.value.projectId ? path + '?proyecto=' + params.value.projectId : path
}
function rowApi(row) {
  return fill(recordApi(props.config), { ...params.value, [idKey.value]: row.id })
}
function displayName(row) {
  const title = (row?.givenName && [row.givenName, row.familyName].filter(Boolean).join(' ')) || (row?.call || row)?.title || (row?.call || row)?.name || row?.originalFileName || row?.studentNumber
  return title || props.config.title
}
const title = computed(() => props.mode === 'create' ? 'Registrar proyecto' : detail.value ? displayName(record.value) : props.config.title)

function openCreate() {
  if (editor.value) return
  if (props.config.createPath) {
    void router.push(props.config.createPath)
    return
  }
  editor.value = { fields: props.config.createFields || props.config.fields, method: 'post', path: fullApi.value,
    title: props.config.createLabel || 'Agregar registro', confirmation: props.config.createConfirmation }
}
function openEdit() {
  if (editor.value) return
  editor.value = { fields: props.config.fields.filter(([key]) => key !== 'roleIds' || userCapabilities.value?.manageRoles), row: record.value, method: 'put', path: fullApi.value, title: 'Editar registro' }
}
function openAction(action) {
  if (editor.value) return
  if (!action.fields) {
    void mutate(action.method, fill(action.api, params.value), action.body, action.label, action.confirmation)
    return
  }
  editor.value = { ...action, path: fill(action.api, params.value), title: action.label, row: action.useRecord ? record.value : undefined }
}
function openNewProject() {
  return {
    fields: props.config.createFields, groups: props.config.groups, path: props.config.api, method: 'post',
    title: 'Datos del proyecto', submitLabel: 'Registrar proyecto',
  }
}

async function mutate(method, path, body, title, message, leave = false) {
  if (running.value) return
  running.value = true
  actionError.value = ''
  notice.value = ''
  try {
    if (!await confirm({ title, message, okText: title })) return
    if (controller.signal.aborted) return
    await write(method, path, body, controller.signal)
    if (controller.signal.aborted) return
    if (path.endsWith('/reset-password')) {
      notice.value = userCapabilities.value?.localAccounts
        ? 'Se envió el enlace de contraseña.' : 'Se restableció el acceso de pruebas.'
    } else notice.value = 'Cambio confirmado.'
    if (leave) await router.replace(back.value)
    else revision.value++
  } catch (cause) {
    if (!controller.signal.aborted) {
      actionError.value = errorMessage(cause) + (uncertain(cause) ? ' Revisa el estado actualizado antes de volver a intentar.' : '')
      revision.value++
    }
  } finally { running.value = false }
}

function remove(row, restore = false) {
  const title = restore ? 'Restaurar' : props.config.key === 'user-roles' ? 'Revocar rol' : 'Dar de baja'
  const path = rowApi(row)
  const message = restore
    ? 'Se recuperará «' + optionLabel(row) + '» con el estado que defina la API.'
    : 'Se desactivará «' + optionLabel(row) + '». Se conservará el historial del registro.'
  return mutate(restore ? 'patch' : 'delete', restore ? path + '/restore' : path, undefined, title, message, detail.value && !restore)
}

async function checkProjectDeletion(row) {
  if (running.value) return
  actionError.value = ''
  notice.value = ''
  running.value = true
  let deleted = false
  try {
    await read(rowApi(row), null, controller.signal)
    if (!controller.signal.aborted) notice.value = 'El proyecto está inactivo y sigue registrado.'
  } catch (cause) {
    if (controller.signal.aborted) return
    deleted = cause.response?.status === 404
    if (!deleted) actionError.value = errorMessage(cause)
  } finally { running.value = false }
  if (deleted) await remove(row, true)
}

function toggleRecord(key, value, row = record.value) {
  const active = key === 'active'
  const title = value ? (active ? 'Activar' : 'Mostrar') : (active ? 'Desactivar' : 'Ocultar')
  const data = active ? { isActive: value } : { isVisible: value }
  void mutate('patch', rowApi(row) + '/' + key, data, title,
    'Se actualizará el estado de «' + optionLabel(row) + '».')
}

async function saved(result) {
  if (detail.value && result?.id != null && result.id === record.value?.id) {
    record.value = { ...record.value, ...result }
  }
  editor.value = null
  notice.value = 'Cambio confirmado.'
  if (props.mode === 'create' && result?.id) {
    await router.replace(fill(itemPath(props.config), { [idKey.value]: result.id }))
  } else if (props.config.key === 'submissions' && result?.id && !detail.value) {
    await router.push(fill(itemPath(props.config), { ...params.value, submissionId: result.id }))
  } else {
    revision.value++
  }
}

function safeExternal(value) {
  if (typeof value !== 'string') return ''
  try {
    const url = new URL(value)
    return ['https:', 'http:'].includes(url.protocol) ? url.href : ''
  } catch { return '' }
}

const detailFields = computed(() => props.config.detailColumns)
const editorContext = computed(() => ({ ...context.value, editing: true }))
const rowColumns = computed(() => props.config.columns || [])
const permittedDocumentTypes = computed(() => {
  if (props.config.key !== 'applications' || auth.isAdmin) return undefined
  return (related.value?.documentRequirements || []).filter(row => row.workflowStage === 'application')
    .map(row => ({ id: row.documentTypeId, label: row.documentTypeName || row.title }))
})
</script>

<template>
  <section class="research-page">
    <header class="tecnm-actions-bar">
      <div>
        <ResearchAction icon="back" label="Volver" v-if="back" :to="back" class="research-back" />
        <h1 ref="heading" tabindex="-1" class="tecnm-page-title">{{ title }}</h1>
        <p v-if="config.subtitle && mode === 'list'" class="tecnm-page-subtitle">{{ config.subtitle }}</p>
      </div>
      <div v-if="mode === 'list' && (canCreate || actions.length)" class="tecnm-page-actions">
        <ResearchAction icon="add" :label="config.createLabel || (config.key === 'projects' ? 'Nuevo proyecto' : 'Agregar registro')" v-if="canCreate" class="tecnm-btn tecnm-btn-primary" type="button" @click="openCreate" />
        <ResearchAction :icon="action.icon || 'confirm'" :label="action.label" v-for="action in actions" :key="action.label" type="button"
          class="tecnm-btn tecnm-btn-secondary" :disabled="running" @click="openAction(action)" />
      </div>
      <div v-if="detail && record && !detailsError && (config.download || rowEditable(record) || actions.length)" class="tecnm-page-actions">
        <DownloadButton v-if="config.download" :path="fill(config.download, params)" :name="record.originalFileName" />
        <ResearchAction icon="edit" label="Editar" v-if="rowEditable(record) && config.edit" class="tecnm-btn tecnm-btn-primary" type="button" @click="openEdit" />
        <ResearchAction :icon="record.isActive ? 'remove' : 'confirm'" :label="record.isActive ? 'Desactivar' : 'Activar'" v-if="!hasEditor && changeLifecycle(record) && config.active" class="tecnm-btn tecnm-btn-secondary" type="button" :disabled="running" @click="toggleRecord('active', !record.isActive)" />
        <ResearchAction :icon="record.isVisible ? 'hide' : 'show'" :label="record.isVisible ? 'Ocultar' : 'Mostrar'" v-if="!hasEditor && changeLifecycle(record) && config.visibility" class="tecnm-btn tecnm-btn-secondary" type="button" :disabled="running" @click="toggleRecord('visibility', !record.isVisible)" />
        <ResearchAction icon="remove" label="Dar de baja" v-if="!hasEditor && canRemove(record) && config.remove" class="tecnm-btn tecnm-btn-danger" type="button" :disabled="running" @click="remove(record)" />
        <ResearchAction :icon="action.icon || 'confirm'" :label="action.label" v-for="action in actions" :key="action.label" type="button" class="tecnm-btn tecnm-btn-secondary" :disabled="running" @click="openAction(action)" />
      </div>
    </header>
    <nav v-if="linkOptions.length && (detail || !config.record)" class="research-section-nav" aria-label="Secciones">
      <router-link v-for="link in linkOptions" :key="link.to" :to="link.to">{{ link.label }}</router-link>
    </nav>
    <p v-if="notice" role="status" class="tecnm-alert tecnm-alert-success">{{ notice }}</p>
    <p v-if="actionError" role="alert" class="tecnm-alert tecnm-alert-danger">{{ actionError }}</p>

    <ResearchRead v-if="config.profile" path="/profiles/me" v-slot="{ data }">
      <div v-if="data?.researcherId || data?.studentId" class="research-actions">
        <ResearchAction icon="detail" label="Mi perfil de investigador" v-if="data.researcherId" class="tecnm-btn tecnm-btn-primary" :to="'/investigadores/' + data.researcherId" />
        <ResearchAction icon="detail" label="Mi perfil de estudiante" v-if="data.studentId" class="tecnm-btn tecnm-btn-primary" :to="'/estudiantes/' + data.studentId" />
      </div>
      <p v-else>Tu cuenta aún no tiene un perfil académico vinculado. Solicita el alta o la vinculación institucional.</p>
    </ResearchRead>
    <ProjectReports v-else-if="config.report" :context="context" :filters="availableFilters" />
    <template v-else-if="mode === 'create'">
      <ResearchForm v-bind="openNewProject()" :context="context" @saved="saved" @cancel="router.push(back)" />
    </template>

    <template v-else-if="detail">
      <p v-if="detailLoading" role="status">Consultando detalle…</p>
      <p v-if="detailsError" role="alert" class="tecnm-alert tecnm-alert-danger">
        {{ detailsError }} <ResearchAction icon="reset" label="Reintentar" type="button" class="tecnm-btn tecnm-btn-secondary" @click="revision++" />
      </p>
      <section v-if="record && !detailsError" class="tecnm-card">
        <div class="tecnm-card-body">
          <ResearchFacts :record="record" :columns="detailFields" :path="fullApi" :context="context" />
          <div v-if="config.publicOutput" class="research-actions">
            <router-link v-if="record.projectId" :to="'/consulta/proyectos/' + record.projectId">Consultar proyecto publicado</router-link>
            <a v-if="safeExternal(record.externalUrl)" :href="safeExternal(record.externalUrl)" target="_blank" rel="noopener noreferrer">Abrir publicación externa</a>
          </div>
          <div v-if="config.publicDocuments && record.documents?.length" class="research-block">
            <h2>Documentos publicados</h2>
            <ul class="research-fact-list">
              <li v-for="item in record.documents" :key="item.id">
                {{ item.title }} <DownloadButton :path="fullApi + '/documents/' + item.id + '/download'" :name="item.title" />
              </li>
            </ul>
          </div>
        </div>
      </section>
    </template>

    <template v-else>
      <p v-if="config.create && editable && !canCreate && config.fields?.some(field => !sourceAvailable(field))">
        Esta cuenta necesita acceso a las opciones requeridas para registrar el recurso.
      </p>
      <ResearchFacts v-if="selected" :record="selected" :path="fullApi" :context="context" />
    </template>

    <ResearchForm v-if="editor" :key="editor.title" v-bind="editor" :context="editorContext"
      :dialog="!editor.confirmation && config.key !== 'projects'"
      :hint="editor.decision ? 'Selecciona un oficio de tipo «Autorización académica» previamente asociado al proyecto.' : undefined"
      @saved="saved" @cancel="editor = null" @verify="revision++" />

    <ResearchTable v-if="mode === 'list' && config.api && !config.report" :path="fullApi" :columns="rowColumns"
      :filters="filters" :context="context" :row-link="config.record ? rowPath : undefined" :revision="revision" sync-query>
      <template v-if="config.download || config.remove || config.restore || config.localDetails || config.activeFromList" #actions="{ row }">
          <ResearchAction icon="detail" label="Ver detalle" v-if="config.localDetails" type="button" class="tecnm-btn tecnm-btn-secondary" @click="selected = row" />
          <DownloadButton v-if="config.download" :path="fill(config.download, { ...params, id: row.id })" :name="row.originalFileName" />
          <ResearchAction :icon="row.isActive ? 'remove' : 'confirm'" :label="row.isActive ? 'Desactivar' : 'Activar'" v-if="config.activeFromList && changeLifecycle(row) && !row.deletedAt" type="button"
            class="tecnm-btn tecnm-btn-sm" :class="row.isActive ? 'tecnm-btn-secondary' : 'tecnm-btn-success'"
            :disabled="running" @click="toggleRecord('active', !row.isActive, row)" />
          <ResearchAction icon="reset" label="Restaurar" v-if="canRemove(row) && config.restore && row.deletedAt" type="button" class="tecnm-btn tecnm-btn-success"
            :disabled="running" @click="remove(row, true)" />
          <ResearchAction icon="detail" label="Revisar baja" v-else-if="config.adminLifecycle && auth.isAdmin && route.query.includeDeleted === 'true' && row.isActive === false"
            type="button" class="tecnm-btn tecnm-btn-secondary" :disabled="running" @click="checkProjectDeletion(row)" />
          <ResearchAction icon="remove" :label="config.removeFromList ? 'Dar de baja' : 'Revocar'" v-else-if="canRemove(row) && config.remove && (config.removeFromList || !config.record)" type="button" class="tecnm-btn tecnm-btn-danger"
            :disabled="running" @click="remove(row)" />
      </template>
    </ResearchTable>
    <TemplateVersions v-if="config.templateVersions && mode === 'list'" />

    <template v-if="(detail && record && !detailsError) || (mode === 'list' && !config.record)">
      <template v-for="block in config.blocks" :key="block.title">
        <section v-if="block.callRequirements" class="research-block">
          <h2>{{ block.title }}</h2>
          <ResearchFacts v-if="related" :record="related" :path="fullApi" :context="context" :columns="['requirements', 'documentRequirements']" />
          <p v-else>Los requisitos ya no están disponibles para esta cuenta.</p>
        </section>
        <DocumentSection v-else-if="block.documents || block.frozenDocuments" :path="fill(block.api, params)" :title="block.title"
          :context="context" :writable="detail ? rowEditable(record) : editable" :frozen="block.frozenDocuments"
          :permitted-types="permittedDocumentTypes" />
        <section v-else-if="block.columns" class="research-block">
          <h2>{{ block.title }}</h2><ResearchTable :path="fill(block.api, params)" :columns="block.columns" :context="context" :revision="revision" />
        </section>
        <ResearchRead v-else :path="fill(block.api, params)" :title="block.title" :revision="revision" :context="context" />
      </template>
    </template>
  </section>
</template>
