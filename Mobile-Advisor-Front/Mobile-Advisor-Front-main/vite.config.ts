import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const apiTarget = 'http://localhost:5199';

export default defineConfig({
  plugins: [react()],
  server: {
    host: '0.0.0.0',
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': { target: apiTarget },
      '/hubs': { target: apiTarget, ws: true },
      '/openapi': { target: apiTarget },
      '/scalar': { target: apiTarget }
    }
  }
});
