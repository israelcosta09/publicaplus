import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider } from '@tanstack/react-router';
import { ProvedorAuth } from '@shared/autenticacao/contextoAuth';
import { roteador } from '@shell/rotas';
import '@shared/estilos/tokens-caderno.css';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      retry: 1,
    },
  },
});

const elementoRaiz = document.getElementById('root');
if (!elementoRaiz) {
  throw new Error('Elemento #root não encontrado no DOM.');
}

createRoot(elementoRaiz).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <ProvedorAuth>
        <RouterProvider router={roteador} />
      </ProvedorAuth>
    </QueryClientProvider>
  </StrictMode>
);
