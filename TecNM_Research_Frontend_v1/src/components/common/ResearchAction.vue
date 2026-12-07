<script setup>
import { ref } from 'vue'
import {
  ArrowLeft, ArrowRight, ArrowUpRight, Check, ChevronLeft, ChevronRight, CircleMinus, CirclePlus,
  Download, Eye, EyeOff, FileSearch, Filter, KeyRound, LoaderCircle, LogIn, LogOut,
  Mail, Paperclip, Pencil, RotateCcw, Search, Send, X,
} from '@lucide/vue'

defineProps({
  label: { type: String, required: true },
  icon: { type: String, required: true },
  to: [String, Object],
  type: { type: String, default: 'button' },
  showLabel: Boolean,
  busy: Boolean,
})

const control = ref(null)
defineExpose({ focus: () => control.value?.focus() })

const icons = {
  add: CirclePlus, back: ArrowLeft, next: ArrowRight, open: ArrowUpRight, confirm: Check,
  previousPage: ChevronLeft, nextPage: ChevronRight, remove: CircleMinus, download: Download,
  show: Eye, hide: EyeOff, detail: FileSearch, filter: Filter, key: KeyRound, login: LogIn,
  logout: LogOut, mail: Mail, attach: Paperclip, edit: Pencil, reset: RotateCcw,
  search: Search, send: Send, close: X,
}
</script>

<template>
  <component ref="control" :is="to ? 'RouterLink' : 'button'" :to="to" :type="to ? undefined : type"
    class="research-action" :class="{ 'research-action-icon-only': !showLabel }"
    :aria-label="label" :aria-busy="busy || undefined" :title="label">
    <LoaderCircle v-if="busy" class="research-action-spinner" :size="18" aria-hidden="true" />
    <component v-else :is="icons[icon]" :size="18" aria-hidden="true" />
    <span v-if="showLabel">{{ label }}</span>
  </component>
</template>
