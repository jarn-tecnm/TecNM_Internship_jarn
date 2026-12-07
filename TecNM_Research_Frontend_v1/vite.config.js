import { fileURLToPath, URL } from 'node:url'
import { defineConfig, loadEnv } from 'vite'
import vue from '@vitejs/plugin-vue'

const frontendDir = fileURLToPath(new URL('.', import.meta.url))
const loopback = ['localhost', '127.0.0.1', '[::1]']

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, frontendDir, 'RESEARCH_')
  const target = env.RESEARCH_BACKEND_URL || 'http://127.0.0.1:5186'
  const upstream = new URL(target)
  if (upstream.protocol !== 'https:' && !(upstream.protocol === 'http:' && loopback.includes(upstream.hostname)))
    throw new Error('El proxy de desarrollo solo permite HTTP hacia una dirección local.')
  return {
    plugins: [vue()],
    resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
    server: { host: 'localhost', port: 5085, strictPort: true,
      proxy: { '/api': { target, changeOrigin: false } } },
  }
})
