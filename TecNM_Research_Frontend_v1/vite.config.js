import { fileURLToPath, URL } from 'node:url'
import { readFileSync } from 'node:fs'
import { defineConfig, loadEnv } from 'vite'
import vue from '@vitejs/plugin-vue'

const frontendDir = fileURLToPath(new URL('.', import.meta.url))
const loopback = ['localhost', '127.0.0.1', '[::1]']

export default defineConfig(({ command, mode }) => {
  const env = loadEnv(mode, frontendDir, 'RESEARCH_')
  const hasTls = Boolean(env.RESEARCH_HTTPS_CERT || env.RESEARCH_HTTPS_KEY)
  let https
  if (command === 'serve' && hasTls) {
    if (!env.RESEARCH_HTTPS_CERT || !env.RESEARCH_HTTPS_KEY)
      throw new Error('Para HTTPS en Vite, proporciona tanto el certificado como la clave.')
    https = { cert: readFileSync(env.RESEARCH_HTTPS_CERT), key: readFileSync(env.RESEARCH_HTTPS_KEY) }
  }
  const target = env.RESEARCH_BACKEND_URL || (hasTls ? 'https://localhost:7185' : 'http://127.0.0.1:5186')
  const upstream = new URL(target)
  const allowSelfSigned = env.RESEARCH_DEV_SELF_SIGNED === '1'
  if ((upstream.protocol !== 'https:' || allowSelfSigned) && !loopback.includes(upstream.hostname))
    throw new Error('El proxy de desarrollo solo permite HTTP o certificados sin verificar hacia loopback.')
  return {
    plugins: [vue()],
    resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
    server: { host: 'localhost', port: 5085, strictPort: true, https,
      proxy: { '/api': { target, changeOrigin: false, secure: !allowSelfSigned } } },
  }
})
