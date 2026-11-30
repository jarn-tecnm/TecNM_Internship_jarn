<script setup>
import { nextTick, ref, watch } from 'vue'
import { useConfirm } from '@/composables/useConfirm'

const {
  isVisible,
  confirmTitle,
  confirmMessage,
  confirmOkText,
  confirmCancelText,
  handleOk,
  handleCancel,
} = useConfirm()

const dialog = ref(null)
const cancel = ref(null)
let previousFocus = null
watch(isVisible, async visible => {
  if (visible) {
    previousFocus = document.activeElement
    await nextTick()
    cancel.value?.focus()
  } else {
    await nextTick()
    if (previousFocus?.isConnected) previousFocus.focus()
    previousFocus = null
  }
})
function handleKey(event) {
  if (event.key === 'Escape') {
    event.preventDefault()
    handleCancel()
  }
  if (event.key !== 'Tab') return
  const buttons = [...(dialog.value?.querySelectorAll('button:not(:disabled)') || [])]
  const first = buttons[0]
  const last = buttons.at(-1)
  if (event.shiftKey && document.activeElement === first) {
    event.preventDefault()
    last?.focus()
  } else if (!event.shiftKey && document.activeElement === last) {
    event.preventDefault()
    first?.focus()
  }
}
</script>

<template>
  <Teleport to="body">
    <div
      v-if="isVisible"
      ref="dialog"
      class="modal-backdrop active research-confirm-backdrop"
      role="dialog"
      aria-modal="true"
      aria-labelledby="research-confirm-title"
      aria-describedby="research-confirm-message"
      @keydown="handleKey"
      @click.self="handleCancel"
    >
      <div class="modal-card research-confirm-card">
        <div class="tecnm-modal-header">
          <h3 id="research-confirm-title" class="tecnm-modal-title">{{ confirmTitle }}</h3>
          <button
            type="button"
            class="tecnm-modal-close"
            aria-label="Cerrar"
            @click="handleCancel"
          >
            &times;
          </button>
        </div>
        <div class="tecnm-card-body research-confirm-body">
          <p id="research-confirm-message">
            {{ confirmMessage }}
          </p>
        </div>
        <div class="tecnm-modal-footer">
          <button
            type="button"
            ref="cancel"
            class="tecnm-btn tecnm-btn-secondary"
            @click="handleCancel"
          >
            {{ confirmCancelText }}
          </button>
          <button
            type="button"
            class="tecnm-btn tecnm-btn-primary"
            @click="handleOk"
          >
            {{ confirmOkText }}
          </button>
        </div>
      </div>
    </div>
  </Teleport>
</template>
