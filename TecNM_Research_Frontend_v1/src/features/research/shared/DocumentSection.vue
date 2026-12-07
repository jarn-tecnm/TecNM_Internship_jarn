<script setup>
import ResearchAction from '@/components/common/ResearchAction.vue'
import { computed, onBeforeUnmount, ref } from 'vue'
import { useConfirm } from '@/composables/useConfirm'
import { reference } from './resources'
import { referenceSource } from './fields'
import { errorMessage, fileError, read, uncertain, uploadDocument, write } from './researchApi'
import DownloadButton from './DownloadButton.vue'
import ResearchForm from './ResearchForm.vue'
import ResearchTable from './ResearchTable.vue'

const props = defineProps({
  path: String, context: Object, title: String, writable: Boolean, frozen: Boolean, permittedTypes: Array,
})
const emit = defineEmits(['changed'])
const { confirm } = useConfirm()
const revision = ref(0)
const open = ref(false)
const stored = ref(null)
const message = ref('')
const draftTitle = ref('')
const fault = ref('')
const acting = ref(false)
const controller = new AbortController()
onBeforeUnmount(() => controller.abort())

const context = computed(() => ({ ...props.context, permittedTypes: props.permittedTypes }))
const canUpload = computed(() => {
  const options = referenceSource('document-types', context.value)
  return Boolean(options?.path || options?.items?.length)
})
const fields = computed(() => stored.value
  ? [['title', 'Título de la relación', 'text', { maxLength: 300, required: true }]]
  : [['title', 'Título de la relación', 'text', { maxLength: 300, required: true }],
    reference('documentTypeId', 'Tipo documental', 'document-types', { required: true }),
    ['file', 'Archivo (máximo 30 MiB)', 'file', { required: true }]])
const columns = computed(() => props.frozen
  ? ['title', 'versionNumber', 'originalFileName', 'sizeBytes']
  : ['title', 'versionNumber', 'originalFileName', 'isCurrent', 'isVisible'])

async function findAssociation(title, signal) {
  let page = 1
  let result
  do {
    result = await read(props.path, { search: title, documentTypeId: stored.value.documentTypeId, pageNumber: page++, pageSize: 50 }, signal)
    const match = result.items.find(row => row.documentId === stored.value.id && row.title.trim().toLowerCase() === title.trim().toLowerCase())
    if (match) return match
  } while (result.hasNextPage)
  return null
}

async function associate(body, signal) {
  draftTitle.value = body.title
  if (!stored.value) {
    const problem = fileError(body.file)
    if (problem) throw Object.assign(new Error(problem), { userMessage: problem, recoverable: true })
    stored.value = await uploadDocument(body.documentTypeId, body.file, signal)
    message.value = 'Archivo cargado. Falta confirmar su asociación.'
  } else {
    const match = await findAssociation(body.title, signal)
    if (match) return match
  }
  try {
    return await write('post', props.path, { documentId: stored.value.id, title: body.title }, signal)
  } catch (cause) {
    if (uncertain(cause) && !signal.aborted) {
      try {
        const match = await findAssociation(body.title, signal)
        if (match) return match
      } catch { /* El siguiente intento volverá a consultar la colección. */ }
    }
    throw Object.assign(cause, {
      userMessage: 'El archivo se cargó. ' + errorMessage(cause) + ' Puedes volver a intentar la asociación.',
      recoverable: true,
    })
  }
}

function close(saved = false) {
  open.value = false
  if (saved) {
    stored.value = null
    draftTitle.value = ''
    message.value = 'Documento asociado.'
    revision.value++
    emit('changed')
  }
}

async function change(row, visibility) {
  if (acting.value) return
  acting.value = true
  fault.value = ''
  try {
    const label = visibility ? (row.isVisible ? 'Ocultar' : 'Mostrar') : 'Hacer vigente'
    if (!await confirm({ title: label, message: 'Se actualizará la relación «' + row.title + '». El archivo se conserva en el historial.' })) return
    await write('patch', props.path + '/' + row.id + (visibility ? '/visibility' : '/current'),
      visibility ? { isVisible: !row.isVisible } : undefined, controller.signal)
    revision.value++
    emit('changed')
  } catch (cause) {
    if (!controller.signal.aborted) {
      fault.value = errorMessage(cause)
      revision.value++
    }
  } finally { acting.value = false }
}
</script>
<template>
  <section class="research-block">
    <h2 v-if="title">{{ title }}</h2>
    <p v-if="message" role="status">{{ message }}</p>
    <p v-if="fault" role="alert" class="tecnm-alert tecnm-alert-danger">{{ fault }}</p>
    <p v-if="writable && !frozen && !canUpload && !stored">
      La carga requiere que tu cuenta pueda consultar los tipos documentales aplicables.
    </p>
    <div v-if="writable && !frozen && !open && (canUpload || stored)" class="research-actions">
      <ResearchAction icon="attach" :label="stored ? 'Continuar asociación' : 'Adjuntar archivo'" type="button" class="tecnm-btn tecnm-btn-primary" @click="open = true" />
      <ResearchAction icon="reset" label="Usar otro archivo" v-if="stored" type="button" class="tecnm-btn tecnm-btn-secondary" @click="stored = null; draftTitle = ''; message = ''" />
    </div>
    <ResearchForm v-if="open" title="Asociar documento" submit-label="Guardar documento" :fields="fields" :row="{ title: draftTitle }" :context="context" :submit-request="associate"
      @saved="close(true)" @cancel="close()" @verify="revision++" />
    <ResearchTable :path="path" :columns="columns" :revision="revision">
      <template #actions="{ row }">
        <DownloadButton :path="path + '/' + row.id + '/download'" :name="row.originalFileName" />
        <template v-if="writable && !frozen">
          <ResearchAction :icon="row.isVisible ? 'hide' : 'show'" :label="row.isVisible ? 'Ocultar' : 'Mostrar'" type="button" class="tecnm-btn tecnm-btn-secondary tecnm-btn-sm" :disabled="acting" @click="change(row, true)" />
          <ResearchAction icon="confirm" label="Hacer vigente" v-if="!row.isCurrent" type="button" class="tecnm-btn tecnm-btn-secondary tecnm-btn-sm" :disabled="acting" @click="change(row, false)" />
        </template>
      </template>
    </ResearchTable>
  </section>
</template>
