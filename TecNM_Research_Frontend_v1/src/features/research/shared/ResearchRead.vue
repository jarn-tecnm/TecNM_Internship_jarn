<script setup>
import ResearchAction from '@/components/common/ResearchAction.vue'
import { ref, watch } from 'vue'
import { errorMessage, isCanceled, read } from './researchApi'
import ResearchFacts from './ResearchFacts.vue'

const props = defineProps({ path: String, title: String, revision: Number, columns: Array, context: Object })
const data = ref(null)
const busy = ref(false)
const error = ref('')
const retry = ref(0)
watch([() => props.path, () => props.revision, retry], async (_, previous, onCleanup) => {
  const controller = new AbortController()
  onCleanup(() => controller.abort())
  if (previous?.[0] !== props.path) data.value = null
  busy.value = true
  error.value = ''
  try {
    const result = await read(props.path, null, controller.signal)
    if (!controller.signal.aborted) data.value = result
  } catch (cause) {
    if (!controller.signal.aborted && !isCanceled(cause)) error.value = errorMessage(cause)
  } finally {
    if (!controller.signal.aborted) busy.value = false
  }
}, { immediate: true })
</script>
<template>
  <section class="research-block">
    <h2 v-if="title">{{ title }}</h2>
    <p v-if="busy" role="status">Consultando…</p>
    <p v-else-if="error" class="tecnm-alert tecnm-alert-danger" role="alert">
      {{ error }} <ResearchAction icon="reset" label="Reintentar" type="button" class="tecnm-btn tecnm-btn-secondary" @click="retry++" />
    </p>
    <slot v-else :data="data"><ResearchFacts :record="data" :columns="columns" :path="path" :context="context" /></slot>
  </section>
</template>
