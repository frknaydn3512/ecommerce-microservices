import { createContext, useContext, useState } from "react";
import type { ReactNode } from "react";
import { api, AUTH_KEY } from "./api";
import type { AuthResponse } from "./types";

interface AuthContextValue {
  user: AuthResponse | null;
  login: (email: string, password: string) => Promise<void>;
  register: (email: string, password: string) => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

function loadUser(): AuthResponse | null {
  try {
    const raw = localStorage.getItem(AUTH_KEY);
    if (!raw) return null;
    const user = JSON.parse(raw) as AuthResponse;
    return new Date(user.expiresAt) > new Date() ? user : null;
  } catch {
    return null;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthResponse | null>(loadUser);

  function save(res: AuthResponse) {
    localStorage.setItem(AUTH_KEY, JSON.stringify(res));
    setUser(res);
  }

  async function login(email: string, password: string) {
    save(await api<AuthResponse>("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({ email, password }),
    }));
  }

  async function register(email: string, password: string) {
    save(await api<AuthResponse>("/api/auth/register", {
      method: "POST",
      body: JSON.stringify({ email, password }),
    }));
  }

  function logout() {
    localStorage.removeItem(AUTH_KEY);
    setUser(null);
  }

  return (
    <AuthContext.Provider value={{ user, login, register, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth, AuthProvider içinde kullanılmalı");
  return ctx;
}