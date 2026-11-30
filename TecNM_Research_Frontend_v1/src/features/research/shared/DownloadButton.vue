<script setup>
import { onBeforeUnmount, ref } from 'vue'
import { download, errorMessage } from './researchApi'

const props = defineProps({ path: String, name: String, params: Object, label: { type: String, default: 'Descargar' } })
const busy = ref(false)
const error = ref('')
const controller = new AbortController()
onBeforeUnmount(() => controller.abort())
async function save() {
  if (busy.value) return
  busy.value = true
  error.value = ''
  try { await download(props.path, props.name, props.params, controller.signal) }
  catch (cause) { if (!controller.signal.aborted) error.value = errorMessage(cause) }
  finally { busy.value = false }
}
</script>
<template>
  <button type="button" class="tecnm-btn tecnm-btn-secondary" :disabled="busy" @click="save">{{ busy ? 'Descargando…' : label }}</button>
  <small v-if="error" role="alert" class="research-field-error">{{ error }}</small>
</template>
