import { fileURLToPath, URL } from 'node:url'
import { readFileSync } from 'node:fs'
import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

export default defineConfig(({ command }) => {
  let https
  if (command === 'serve') {
    if (!process.env.RESEARCH_HTTPS_CERT || !process.env.RESEARCH_HTTPS_KEY)
      throw new Error('Configura RESEARCH_HTTPS_CERT y RESEARCH_HTTPS_KEY. El login usa cookies Secure y requiere HTTPS.')
    https = { cert: readFileSync(process.env.RESEARCH_HTTPS_CERT), key: readFileSync(process.env.RESEARCH_HTTPS_KEY) }
  }
  const target = process.env.RESEARCH_BACKEND_URL || 'https://localhost:7185'
  const allowSelfSigned = process.env.RESEARCH_DEV_SELF_SIGNED === '1'
  if (allowSelfSigned && !['localhost', '127.0.0.1', '[::1]'].includes(new URL(target).hostname))
    throw new Error('La excepción de certificado de desarrollo solo se permite en loopback.')
  return {
    plugins: [vue()],
    resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
    server: { port: 5085, strictPort: true, https,
      proxy: { '/api': { target, changeOrigin: false, secure: !allowSelfSigned } } },
  }
})
