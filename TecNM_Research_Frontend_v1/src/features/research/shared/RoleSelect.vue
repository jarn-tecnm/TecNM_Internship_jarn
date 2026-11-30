<script setup>
import { onMounted, onUnmounted, ref } from 'vue'
import { read, errorMessage } from './researchApi'

defineProps({ id: String })
const model = defineModel({ type: Array, required: true })
const options = ref([])
const error = ref('')
const controller = new AbortController()
onUnmounted(() => controller.abort())
onMounted(async () => {
  try {
    let pageNumber = 1
    let page
    do {
      page = await read('/reference-data/roles/options', { pageNumber: pageNumber++, pageSize: 100 }, controller.signal)
      options.value.push(...page.items.filter(role => role.code !== 'administrator'))
    } while (page.hasNextPage)
  } catch (cause) {
    if (!controller.signal.aborted) error.value = errorMessage(cause)
  }
})
</script>

<template>
  <select :id="id" v-model="model" multiple class="tecnm-form-control">
    <option v-for="role in options" :key="role.id" :value="role.id">{{ role.label }}</option>
  </select>
  <small>Para seleccionar varios roles, mantén presionada la tecla Ctrl o Comando.</small>
  <small v-if="error" role="alert" class="research-field-error">{{ error }}</small>
</template>
