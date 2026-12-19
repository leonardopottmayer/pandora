import { defineConfig, loadEnv } from 'vite'
import { fileURLToPath, URL } from 'node:url'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { viteStaticCopy } from 'vite-plugin-static-copy'
import { readFileSync, writeFileSync } from 'node:fs'
import { resolve } from 'node:path'

// https://vite.dev/config/
export default defineConfig(({ mode }) => ({
  plugins: [
    react(),
    // Every release gets its own service worker (public/sw.js), so the browser installs it and the
    // app offers to reload.
    {
      name: 'service-worker-build-id',
      apply: 'build',
      writeBundle(options) {
        const file = resolve(options.dir ?? 'dist', 'sw.js')
        writeFileSync(file, readFileSync(file, 'utf8').replace('__BUILD_ID__', Date.now().toString(36)))
      },
    },
    tailwindcss(),
    // The hands-free voice detector (Silero VAD) loads its model, worklet and ONNX runtime from /vad/,
    // served by the app itself rather than a CDN.
    viteStaticCopy({
      targets: [
        { src: 'node_modules/@ricky0123/vad-web/dist/vad.worklet.bundle.min.js', dest: 'vad', rename: { stripBase: true } },
        { src: 'node_modules/@ricky0123/vad-web/dist/silero_vad_v5.onnx', dest: 'vad', rename: { stripBase: true } },
        { src: 'node_modules/onnxruntime-web/dist/ort-wasm-simd-threaded.wasm', dest: 'vad', rename: { stripBase: true } },
        { src: 'node_modules/onnxruntime-web/dist/ort-wasm-simd-threaded.mjs', dest: 'vad', rename: { stripBase: true } },
      ],
    }),
  ],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  server: {
    // Serves the API on the dev server's own origin, as nginx does in production: Pandora Desktop
    // pointed at this server calls `<server>/api/...` with its device key.
    proxy: {
      '/api': { target: loadEnv(mode, process.cwd(), '').VITE_API_URL || 'https://localhost:61182', secure: false },
    },
  },
}))
