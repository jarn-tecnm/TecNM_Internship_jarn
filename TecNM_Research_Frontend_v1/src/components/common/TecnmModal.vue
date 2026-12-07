<script setup>
import ResearchAction from '@/components/common/ResearchAction.vue'
import { nextTick, onBeforeUnmount, ref, useId, watch } from 'vue'

const props = defineProps({
  modelValue: Boolean,
  title: { type: String, default: '' },
  maxWidth: { type: String, default: '' },
  closable: { type: Boolean, default: true },
  wide: Boolean,
})
const emit = defineEmits(['update:modelValue', 'close'])
const dialog = ref(null)
const titleId = useId()
let previousFocus
let previousOverflow

function close() {
  if (!props.closable) return
  emit('update:modelValue', false)
  emit('close')
}

function closeEffects() {
  if (previousOverflow === undefined) return
  document.body.style.overflow = previousOverflow
  previousOverflow = undefined
  const opener = previousFocus
  previousFocus = null
  nextTick(() => { if (opener?.isConnected) opener.focus() })
}

watch(() => props.modelValue, async visible => {
  if (!visible) {
    closeEffects()
    return
  }
  previousFocus = document.activeElement
  previousOverflow = document.body.style.overflow
  document.body.style.overflow = 'hidden'
  await nextTick()
  dialog.value?.focus()
}, { immediate: true })

function handleKey(event) {
  if (event.key === 'Escape') {
    event.preventDefault()
    close()
  }
  if (event.key !== 'Tab') return
  const controls = [...dialog.value.querySelectorAll('a[href], button, input, select, textarea, [tabindex="0"]')]
    .filter(control => !control.matches(':disabled') && control.getClientRects().length)
  const active = document.activeElement
  const first = controls[0]
  const last = controls.at(-1)
  if (!first || (event.shiftKey ? active === first || active === dialog.value : active === last)) {
    event.preventDefault()
    const target = event.shiftKey ? last : first
    target?.focus()
  }
}

onBeforeUnmount(closeEffects)
</script>

<template>
  <Teleport to="body">
    <Transition name="modal-fade">
      <div v-if="modelValue" class="modal-backdrop active" @click.self="close">
        <div ref="dialog" class="modal-card research-modal-card" :class="{ 'research-modal-wide': wide }"
          :style="maxWidth ? { maxWidth } : undefined" role="dialog" aria-modal="true"
          :aria-labelledby="titleId" tabindex="-1" @keydown="handleKey">
          <div class="tecnm-modal-header">
            <h3 :id="titleId" class="tecnm-modal-title"><slot name="title">{{ title }}</slot></h3>
            <ResearchAction icon="close" label="Cerrar" v-if="closable" type="button" class="tecnm-modal-close" @click="close" />
          </div>
          <div class="tecnm-card-body research-modal-body"><slot /></div>
          <div v-if="$slots.footer" class="tecnm-modal-footer"><slot name="footer" /></div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>
