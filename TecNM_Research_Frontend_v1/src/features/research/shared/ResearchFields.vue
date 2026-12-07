<script setup>
import { useId } from 'vue'
import ResearchDateTimeInput from './ResearchDateTimeInput.vue'
import RoleSelect from './RoleSelect.vue'
import ReferenceSelect from './ReferenceSelect.vue'
import { isCodeField } from './fields'
import { documentTypes } from './researchApi'

const props = defineProps({
  fields: Array, values: Object, context: Object,
  errors: { type: Object, default: () => ({}) }, groups: { type: Object, default: () => ({}) },
  prefix: { type: String, default: '' },
})
const uid = useId()
const inputId = key => uid + '-' + key
function setReference(key, value) {
  if (props.values[key] === value) return
  props.values[key] = value
  for (const [dependent, , , options] of props.fields) {
    if (options?.dependsOn === key) props.values[dependent] = ''
  }
}
function uppercaseCode(key, input) {
  const { selectionStart, selectionEnd, value } = input
  const code = value.toUpperCase()
  props.values[key] = code
  if (value === code) return
  input.value = code
  if (selectionStart != null && selectionEnd != null)
    input.setSelectionRange(value.slice(0, selectionStart).toUpperCase().length, value.slice(0, selectionEnd).toUpperCase().length)
}
const feedback = key => props.errors[(props.prefix + key).toLowerCase()]
</script>

<template>
  <div class="tecnm-form-grid research-form-grid">
    <template v-for="[key, label, type, options = {}] in fields" :key="key">
      <fieldset v-if="type === 'group'" class="research-field-full">
        <legend>{{ label }}</legend>
        <ResearchFields :fields="groups[key]" :values="values[key]" :context="context" :errors="errors" :prefix="prefix + key + '.'" />
      </fieldset>
      <div v-else class="tecnm-form-group research-field" :class="{ 'research-field-full': type === 'textarea' }">
        <label class="tecnm-field-label" :for="inputId(key)">{{ label }}<span v-if="options.required" aria-hidden="true"> *</span></label>
        <RoleSelect v-if="type === 'roles'" :id="inputId(key)" v-model="values[key]" />
        <ReferenceSelect v-else-if="type === 'select'" :model-value="values[key]" @update:model-value="setReference(key, $event)"
          :key="options.dependsOn ? values[options.dependsOn] : key"
          :option-params="options.dependsOn && values[options.dependsOn] ? { [options.dependsOn]: values[options.dependsOn] } : undefined"
          :id="inputId(key)" :choices="options.choices"
          :source="options.source" :context="context" :required="options.required" :invalid="Boolean(feedback(key))"
          :description="feedback(key) ? inputId(key) + '-feedback' : undefined" />
        <textarea class="tecnm-form-control" v-else-if="type === 'textarea'" v-model="values[key]" :id="inputId(key)" rows="3" :required="options.required"
          :maxlength="options.maxLength" :aria-invalid="Boolean(feedback(key)) || undefined" :aria-describedby="feedback(key) ? inputId(key) + '-feedback' : undefined" />
        <input v-else-if="type === 'checkbox'" v-model="values[key]" type="checkbox" :id="inputId(key)">
        <input v-else-if="type === 'file'" class="tecnm-form-control" :id="inputId(key)" type="file" :accept="options.accept || documentTypes"
          :required="options.required && !values[key]" @change="values[key] = $event.target.files[0] || null">
        <ResearchDateTimeInput v-else-if="type === 'datetime-local'" :id="inputId(key)" v-model="values[key]"
          :required="options.required" :invalid="Boolean(feedback(key))"
          :description="feedback(key) ? inputId(key) + '-feedback' : undefined" />
        <input v-else-if="type === 'text' && isCodeField(key)" class="tecnm-form-control" :value="values[key]"
          :id="inputId(key)" type="text" autocapitalize="characters" :required="options.required" :maxlength="options.maxLength"
          :aria-invalid="Boolean(feedback(key)) || undefined" :aria-describedby="feedback(key) ? inputId(key) + '-feedback' : undefined"
          @input="uppercaseCode(key, $event.target)">
        <input class="tecnm-form-control" v-else v-model="values[key]" :type="type" :id="inputId(key)" :required="options.required"
          :maxlength="options.maxLength" :min="options.min" :max="options.max" :step="options.step"
          :aria-invalid="Boolean(feedback(key)) || undefined" :aria-describedby="feedback(key) ? inputId(key) + '-feedback' : undefined">
        <small v-if="feedback(key)" :id="inputId(key) + '-feedback'" class="research-field-error">{{ feedback(key) }}</small>
      </div>
    </template>
  </div>
</template>
