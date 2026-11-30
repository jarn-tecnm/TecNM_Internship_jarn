import { ref } from 'vue'

const isVisible = ref(false)
const confirmTitle = ref('Confirmación')
const confirmMessage = ref('')
const confirmOkText = ref('Aceptar')
const confirmCancelText = ref('Cancelar')
let resolvePromise = null

export function useConfirm() {
  function confirm({
    title = 'Confirmación',
    message = '¿Está seguro de realizar esta acción?',
    okText = 'Aceptar',
    cancelText = 'Cancelar',
  } = {}) {
    resolvePromise?.(false)
    confirmTitle.value = title
    confirmMessage.value = message
    confirmOkText.value = okText
    confirmCancelText.value = cancelText
    isVisible.value = true

    return new Promise((resolve) => {
      resolvePromise = resolve
    })
  }

  function finish(result) {
    const resolve = resolvePromise
    resolvePromise = null
    isVisible.value = false
    resolve?.(result)
  }

  const handleOk = () => finish(true)
  const handleCancel = () => finish(false)

  return {
    isVisible,
    confirmTitle,
    confirmMessage,
    confirmOkText,
    confirmCancelText,
    confirm,
    handleOk,
    handleCancel,
  }
}
