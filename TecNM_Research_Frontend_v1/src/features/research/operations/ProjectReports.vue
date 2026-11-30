<script setup>
import { computed, ref } from 'vue'
import DownloadButton from '../shared/DownloadButton.vue'
import ResearchFields from '../shared/ResearchFields.vue'
import { filterValues, formValues } from '../shared/fields'

const props = defineProps({ context: Object, filters: Array })
const values = ref(formValues(props.filters))
const format = ref('xlsx')
const params = computed(() => ({ ...filterValues(props.filters, values.value), format: format.value }))
</script>
<template>
  <form class="research-editor" @submit.prevent>
    <ResearchFields :fields="filters" :context="context" :values="values" />
    <div class="research-field">
      <label for="export-format">Formato del reporte</label>
      <select id="export-format" v-model="format"><option value="xlsx">Excel (.xlsx)</option><option value="pdf">PDF</option></select>
    </div>
    <p>La descarga incluye los proyectos que cumplen los filtros dentro de tu ámbito.</p>
    <DownloadButton path="/exports/projects" :name="'proyectos.' + format" :params="params" label="Exportar reporte" />
  </form>
</template>
