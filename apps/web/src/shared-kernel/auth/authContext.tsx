import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import { setTokenProvider } from '@shared/api/httpClient';

export interface AuthenticatedUser {
  id: string;
  name: string;
  email: string;
  enrollmentCode?: string;
  roles: string[];
}

export interface AuthState {
  isAuthenticated: boolean;
  isLoading: boolean;
  token: string | null;
  user: AuthenticatedUser | null;
  signIn: () => void;
  signOut: () => void;
}

const AuthContext = createContext<AuthState | null>(null);

const KEYCLOAK_URL = import.meta.env.VITE_KEYCLOAK_URL ?? 'http://localhost:8081';
const KEYCLOAK_REALM = import.meta.env.VITE_KEYCLOAK_REALM ?? 'publicaplus';
const KEYCLOAK_CLIENT_ID = import.meta.env.VITE_KEYCLOAK_CLIENT_ID ?? 'publicaplus-web';

const DEFAULT_DEV_USER: AuthenticatedUser = {
  id: '00000000-0000-0000-0000-000000000001',
  name: 'Estudante Publica+',
  email: 'estudante@publicaplus.edu.br',
  enrollmentCode: '202600123',
  roles: ['STUDENT'],
};

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(() =>
    localStorage.getItem('publicaplus_token')
  );
  const [user, setUser] = useState<AuthenticatedUser | null>(DEFAULT_DEV_USER);
  const [isLoading] = useState(false);

  useEffect(() => {
    setTokenProvider(() => token);
  }, [token]);

  const signIn = useCallback(() => {
    const redirectUri = encodeURIComponent(window.location.origin);
    const oidcUrl =
      `${KEYCLOAK_URL}/realms/${KEYCLOAK_REALM}/protocol/openid-connect/auth` +
      `?client_id=${encodeURIComponent(KEYCLOAK_CLIENT_ID)}` +
      `&response_type=code&scope=openid%20profile%20email&redirect_uri=${redirectUri}`;
    window.location.assign(oidcUrl);
  }, []);

  const signOut = useCallback(() => {
    localStorage.removeItem('publicaplus_token');
    setToken(null);
    setUser(null);
  }, []);

  const value = useMemo<AuthState>(
    () => ({
      isAuthenticated: Boolean(user),
      isLoading,
      token,
      user,
      signIn,
      signOut,
    }),
    [isLoading, signIn, signOut, token, user]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthState {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
}
