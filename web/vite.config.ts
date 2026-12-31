import path from 'node:path';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react()],
  define: {
    'process.env.IS_PREACT': JSON.stringify('false'),
  },
  resolve: {
    alias: {
      '@': path.resolve(__dirname, './src'),
      '@shared': path.resolve(__dirname, './src/shared-kernel'),
      '@shell': path.resolve(__dirname, './src/shell'),
      '@modules': path.resolve(__dirname, './src/modules'),
    },
  },
  server: {
    host: '0.0.0.0',
    port: 5173,
    allowedHosts: ['.trycloudflare.com'],
    proxy: {
      '/api': {
        target: 'http://localhost:5103',
        changeOrigin: true,
      },
      '/realms': {
        target: 'http://127.0.0.1:8080',
        changeOrigin: false,
        configure: (proxy) => {
          proxy.on('proxyReq', (proxyReq, req) => {
            const host = req.headers.host || '';
            const isTunnel = host.endsWith('.trycloudflare.com');
            proxyReq.setHeader('X-Forwarded-Host', host);
            proxyReq.setHeader('X-Forwarded-Proto', isTunnel ? 'https' : 'http');
            proxyReq.setHeader('X-Forwarded-Port', isTunnel ? '443' : '5173');
          });
        },
      },
      '/resources': {
        target: 'http://localhost:8080',
        changeOrigin: false,
        xfwd: true,
      },
      '/js': {
        target: 'http://localhost:8080',
        changeOrigin: false,
        xfwd: true,
      },
    },
  },
});
