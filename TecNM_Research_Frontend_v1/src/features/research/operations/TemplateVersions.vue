<script setup>
import ResearchAction from '@/components/common/ResearchAction.vue'
import { ref } from 'vue'
import DownloadButton from '../shared/DownloadButton.vue'
import ResearchTable from '../shared/ResearchTable.vue'

const query = ref('')
const code = ref('')
function search() { code.value = query.value.trim() }
</script>
<template>
  <section class="research-block">
    <h2>Versiones por código</h2>
    <form class="research-actions" @submit.prevent="search">
      <label for="template-code">Código de plantilla</label>
      <input id="template-code"  :value="query" @input="query = $event.target.value = $event.target.value.toUpperCase()" maxlength="80" required>
      <ResearchAction icon="search" label="Consultar versiones" type="submit" class="tecnm-btn tecnm-btn-secondary" />
    </form>
    <ResearchTable v-if="code" :key="code" :path="'/document-templates/versions/' + encodeURIComponent(code)"
      :columns="['name', 'code', 'versionNumber', 'isCurrent', 'originalFileName']">
      <template #actions="{ row }"><DownloadButton :path="'/document-templates/' + row.id + '/download'" :name="row.originalFileName" /></template>
    </ResearchTable>
  </section>
</template>
