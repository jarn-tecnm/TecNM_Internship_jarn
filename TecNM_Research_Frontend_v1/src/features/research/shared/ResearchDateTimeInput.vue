<script setup>
import { computed } from 'vue'

const props = defineProps({ modelValue: String, id: String, required: Boolean, invalid: Boolean, description: String })
const emit = defineEmits(['update:modelValue'])
const parts = computed(() => (props.modelValue || '').split('T'))
const date = computed(() => parts.value[0] || '')
const time = computed(() => parts.value[1] || '')

function update(day, hours) {
  emit('update:modelValue', day || hours ? day + 'T' + hours : '')
}
</script>

<template>
  <div class="research-datetime-input">
    <input :id="id" :value="date" class="tecnm-form-control" type="date" :required="required || Boolean(time)"
      :aria-invalid="invalid || undefined" :aria-describedby="description" @input="update($event.target.value, time)">
    <input :value="time" class="tecnm-form-control" type="time" aria-label="Hora local" :required="required || Boolean(date)"
      :aria-invalid="invalid || undefined" :aria-describedby="description" @input="update(date, $event.target.value)">
  </div>
</template>
