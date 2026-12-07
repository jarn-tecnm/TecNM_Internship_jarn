<script setup>
import ResearchAction from '@/components/common/ResearchAction.vue'
import { computed, nextTick, onBeforeUnmount, ref } from 'vue'
import { onBeforeRouteLeave, onBeforeRouteUpdate } from 'vue-router'
import TecnmModal from '@/components/common/TecnmModal.vue'
import { useConfirm } from '@/composables/useConfirm'
import { formValues, requestValues } from './fields'
import { errorMessage, fieldErrors, fileError, uncertain, write } from './researchApi'
import ResearchFields from './ResearchFields.vue'

const props = defineProps({
  title: String, fields: Array, row: Object, context: Object, groups: Object, path: String, method: String,
  submitLabel: { type: String, default: 'Guardar' }, confirmation: String, multipart: Boolean, dialog: Boolean, hint: String, submitRequest: Function,
})
const emit = defineEmits(['saved', 'cancel', 'verify'])
const { confirm } = useConfirm()
const values = ref(formValues(props.fields, props.row, props.groups))
const initial = JSON.stringify(values.value)
const fieldsWithErrors = ref({})
const problem = ref('')
const busy = ref(false)
const needsVerification = ref(false)
const form = ref(null)
const controller = new AbortController()
const dirty = computed(() => JSON.stringify(values.value) !== initial ||
  Object.values(values.value).some(value => value instanceof File))
let completed = false

async function allowLeave() {
  if (completed || controller.signal.aborted) return true
  if (busy.value) return false
  return !dirty.value || await confirm({
    title: 'Descartar cambios', message: 'Hay datos sin guardar. ¿Quieres salir del formulario?', okText: 'Descartar',
  })
}
onBeforeRouteLeave(allowLeave)
onBeforeRouteUpdate((to, from) => to.fullPath === from.fullPath || allowLeave())
onBeforeUnmount(() => {
  controller.abort()
  window.removeEventListener('beforeunload', beforeUnload)
})
function beforeUnload(event) {
  if (dirty.value && !completed && !controller.signal.aborted) event.preventDefault()
}
window.addEventListener('beforeunload', beforeUnload)

async function cancel() {
  if (await allowLeave()) emit('cancel')
}
function focusProblem() {
  nextTick(() => form.value?.querySelector('[aria-invalid="true"], [role="alert"]')?.focus())
}
async function save() {
  if (busy.value || needsVerification.value) return
  busy.value = true
  problem.value = ''
  fieldsWithErrors.value = {}
  try {
    if (props.confirmation && !await confirm({ title: props.title, message: props.confirmation, okText: props.submitLabel })) return
    if (controller.signal.aborted) return
    const body = requestValues(props.fields, values.value, props.groups)
    const badWindow = body.opensAt && body.closesAt && body.opensAt >= body.closesAt
    const badDates = body.startsOn && body.endsOn && body.startsOn > body.endsOn
    if (badWindow || badDates) {
      const key = badWindow ? 'closesAt' : 'endsOn'
      problem.value = badWindow ? 'La fecha de cierre debe ser posterior a la apertura.' : 'La fecha de término debe ser igual o posterior al inicio.'
      fieldsWithErrors.value = { [key.toLowerCase()]: problem.value }
      focusProblem()
      return
    }
    let payload = body
    if (props.multipart) {
      const error = fileError(body.file)
      if (error) {
        problem.value = error
        focusProblem()
        return
      }
      payload = new FormData()
      for (const [key, value] of Object.entries(body)) if (value != null) payload.set(key, value)
    }
    const result = props.submitRequest
      ? await props.submitRequest(body, controller.signal)
      : await write(props.method, props.path, payload, controller.signal)
    if (controller.signal.aborted) return
    completed = true
    emit('saved', result)
  } catch (cause) {
    if (controller.signal.aborted) return
    fieldsWithErrors.value = fieldErrors(cause)
    problem.value = cause.userMessage || errorMessage(cause)
    needsVerification.value = !cause.recoverable && uncertain(cause)
    if (needsVerification.value || cause.response?.status === 409) emit('verify')
    focusProblem()
  } finally {
    busy.value = false
  }
}
</script>
<template>
  <component :is="dialog ? TecnmModal : 'div'"
    v-bind="dialog ? { modelValue: true, title, closable: !busy, wide: true } : {}" @close="cancel">
    <form ref="form" class="research-editor" @submit.prevent="save">
      <h2 v-if="title && !dialog" class="tecnm-card-title">{{ title }}</h2>
      <p v-if="hint">{{ hint }}</p>
      <p v-if="problem" role="alert" tabindex="-1" class="tecnm-alert tecnm-alert-danger">{{ problem }}</p>
      <div v-if="needsVerification" class="research-field">
        <p>El servidor pudo haber aplicado el cambio. Revisa el estado actualizado antes de repetir la acción.</p>
        <label><input type="checkbox" @change="needsVerification = !$event.target.checked"> Ya revisé el estado y necesito reintentar.</label>
      </div>
      <fieldset :disabled="busy">
        <ResearchFields :fields="fields" :values="values" :context="context" :groups="groups" :errors="fieldsWithErrors" />
        <div class="tecnm-form-actions">
          <ResearchAction icon="close" label="Cancelar" type="button" class="tecnm-btn tecnm-btn-secondary" @click="cancel" />
          <ResearchAction icon="confirm" :label="busy ? 'Procesando…' : submitLabel" :busy="busy" type="submit" class="tecnm-btn tecnm-btn-primary" :disabled="busy || needsVerification" />
        </div>
      </fieldset>
    </form>
  </component>
</template>
