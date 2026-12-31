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
        target: 'http://localhost:8080',
        changeOrigin: false,
        xfwd: true,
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
