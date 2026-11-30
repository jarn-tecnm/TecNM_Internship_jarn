<script setup>
import { onMounted, ref } from 'vue'
import api from '@/services/api'
import TecnmPagination from '@/components/common/TecnmPagination.vue'
const items = ref([]), page = ref(1), total = ref(0), pages = ref(0), error = ref(''), busy = ref(false)
async function load() {
  busy.value = true; error.value = ''
  try {
    const { data } = await api.get('/v1/document-templates', { params: { pageNumber: page.value, pageSize: 20 } })
    items.value = data.items; total.value = data.totalCount; pages.value = data.totalPages
  } catch { error.value = 'No fue posible consultar las plantillas.' }
  finally { busy.value = false }
}
async function download(item) {
  try {
    const { data } = await api.get(`/v1/document-templates/${item.id}/download`, { responseType: 'blob' })
    const url = URL.createObjectURL(data), link = document.createElement('a')
    link.href = url; link.download = item.originalFileName; link.click(); setTimeout(() => URL.revokeObjectURL(url), 1000)
  } catch { error.value = 'No fue posible descargar el archivo.' }
}
onMounted(load)
</script>
<template>
  <section class="tecnm-card research-access"><h1>Plantillas de Investigación</h1>
    <p v-if="error" role="alert">{{ error }}</p><p v-if="busy" role="status">Consultando…</p>
    <table class="tecnm-table"><thead><tr><th>Nombre</th><th>Versión</th><th>Archivo</th></tr></thead>
      <tbody><tr v-for="item in items" :key="item.id"><td>{{ item.name }}</td><td>{{ item.versionNumber }}</td><td><button class="tecnm-btn tecnm-btn-secondary" @click="download(item)">Descargar</button></td></tr></tbody>
    </table>
    <p v-if="!busy && !items.length">No hay plantillas disponibles.</p>
    <TecnmPagination :current-page="page" :total-pages="pages" :total-count="total" :page-size="20" @update:current-page="page = $event" @page-change="load" />
  </section>
</template>
