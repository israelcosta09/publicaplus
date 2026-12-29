import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import { configurarProvedorToken } from '@shared/api/clienteHttp';

export interface UsuarioAutenticado {
  id: string;
  nome: string;
  email: string;
  matricula?: string;
  papeis: string[];
}

export interface EstadoAuth {
  autenticado: boolean;
  carregando: boolean;
  token: string | null;
  usuario: UsuarioAutenticado | null;
  entrar: () => void;
  sair: () => void;
}

const ContextoAuth = createContext<EstadoAuth | null>(null);

const KEYCLOAK_URL = import.meta.env.VITE_KEYCLOAK_URL ?? 'http://localhost:8081';
const KEYCLOAK_REALM = import.meta.env.VITE_KEYCLOAK_REALM ?? 'publicaplus';
const KEYCLOAK_CLIENT_ID = import.meta.env.VITE_KEYCLOAK_CLIENT_ID ?? 'publicaplus-web';

const USUARIO_DEV_PADRAO: UsuarioAutenticado = {
  id: '00000000-0000-0000-0000-000000000001',
  nome: 'Estudante Publica+',
  email: 'estudante@publicaplus.edu.br',
  matricula: '202600123',
  papeis: ['ALUNO'],
};

export function ProvedorAuth({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(() =>
    localStorage.getItem('publicaplus_token')
  );
  const [usuario, setUsuario] = useState<UsuarioAutenticado | null>(USUARIO_DEV_PADRAO);
  const [carregando] = useState(false);

  useEffect(() => {
    configurarProvedorToken(() => token);
  }, [token]);

  const entrar = useCallback(() => {
    const redirectUri = encodeURIComponent(window.location.origin);
    const urlOidc =
      `${KEYCLOAK_URL}/realms/${KEYCLOAK_REALM}/protocol/openid-connect/auth` +
      `?client_id=${encodeURIComponent(KEYCLOAK_CLIENT_ID)}` +
      `&response_type=code&scope=openid%20profile%20email&redirect_uri=${redirectUri}`;
    window.location.assign(urlOidc);
  }, []);

  const sair = useCallback(() => {
    localStorage.removeItem('publicaplus_token');
    setToken(null);
    setUsuario(null);
  }, []);

  const valor = useMemo<EstadoAuth>(
    () => ({
      autenticado: Boolean(usuario),
      carregando,
      token,
      usuario,
      entrar,
      sair,
    }),
    [carregando, entrar, sair, token, usuario]
  );

  return <ContextoAuth.Provider value={valor}>{children}</ContextoAuth.Provider>;
}

export function useAuth(): EstadoAuth {
  const contexto = useContext(ContextoAuth);
  if (!contexto) {
    throw new Error('useAuth deve ser utilizado dentro de ProvedorAuth');
  }
  return contexto;
}
