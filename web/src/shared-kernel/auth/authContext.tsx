import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import { UserManager, WebStorageStateStore, type User } from 'oidc-client-ts';
import { setTokenProvider } from '@shared/api/httpClient';

export type OidcIdentityProvider = 'google' | 'apple' | 'microsoft';

export interface AuthenticatedUser {
  sub: string;
  name: string;
  email: string;
  accessToken: string;
}

export interface AuthState {
  user: AuthenticatedUser | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  loginWithProvider: (provider?: OidcIdentityProvider) => Promise<void>;
  completeLogin: () => Promise<void>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthState | null>(null);

function createUserManager(): UserManager {
  const origin = typeof window !== 'undefined' ? window.location.origin : 'http://localhost:5173';
  const hostname = typeof window !== 'undefined' ? window.location.hostname : 'localhost';
  const isCloudflareTunnel = hostname.endsWith('.trycloudflare.com');
  return new UserManager({
    authority: isCloudflareTunnel
      ? `${origin}/realms/publicaplus`
      : (import.meta.env.VITE_OIDC_AUTHORITY ?? `http://${hostname}:8080/realms/publicaplus`),
    client_id: import.meta.env.VITE_OIDC_CLIENT_ID ?? 'publicaplus-web',
    redirect_uri: `${origin}/auth/callback`,
    post_logout_redirect_uri: `${origin}/login`,
    response_type: 'code',
    scope: 'openid profile email',
    userStore: new WebStorageStateStore({ store: window.sessionStorage }),
  });
}

function mapOidcUser(oidcUser: User | null): AuthenticatedUser | null {
  if (!oidcUser || oidcUser.expired) {
    return null;
  }

  const profile = oidcUser.profile;
  const fullName =
    profile.name ??
    [profile.given_name, profile.family_name].filter(Boolean).join(' ') ??
    profile.preferred_username ??
    'Estudante Publica+';

  return {
    sub: profile.sub,
    name: fullName || 'Estudante Publica+',
    email: profile.email ?? '',
    accessToken: oidcUser.access_token,
  };
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const userManager = useMemo(() => createUserManager(), []);
  const [user, setUser] = useState<AuthenticatedUser | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    setTokenProvider(() => user?.accessToken ?? null);
  }, [user]);

  useEffect(() => {
    let active = true;

    const handleUserLoaded = (loadedUser: User) => {
      if (active) {
        setUser(mapOidcUser(loadedUser));
      }
    };

    const handleUserUnloaded = () => {
      if (active) {
        setUser(null);
      }
    };

    userManager.events.addUserLoaded(handleUserLoaded);
    userManager.events.addUserUnloaded(handleUserUnloaded);
    userManager.events.addAccessTokenExpired(handleUserUnloaded);

    userManager
      .getUser()
      .then((existingUser) => {
        if (active) {
          setUser(mapOidcUser(existingUser));
        }
      })
      .catch(() => {
        if (active) {
          setUser(null);
        }
      })
      .finally(() => {
        if (active) {
          setIsLoading(false);
        }
      });

    return () => {
      active = false;
      userManager.events.removeUserLoaded(handleUserLoaded);
      userManager.events.removeUserUnloaded(handleUserUnloaded);
      userManager.events.removeAccessTokenExpired(handleUserUnloaded);
    };
  }, [userManager]);

  const loginWithProvider = useCallback(
    async (provider?: OidcIdentityProvider) => {
      await userManager.signinRedirect({
        extraQueryParams: provider ? { kc_idp_hint: provider } : undefined,
      });
    },
    [userManager]
  );

  const completeLogin = useCallback(async () => {
    const oidcUser = await userManager.signinRedirectCallback();
    setUser(mapOidcUser(oidcUser));
  }, [userManager]);

  const logout = useCallback(async () => {
    setUser(null);
    await userManager.signoutRedirect();
  }, [userManager]);

  const value = useMemo<AuthState>(
    () => ({
      user,
      isAuthenticated: Boolean(user),
      isLoading,
      loginWithProvider,
      completeLogin,
      logout,
    }),
    [completeLogin, isLoading, loginWithProvider, logout, user]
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
