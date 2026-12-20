"use client";

import { UserInfo } from "@/app/[empresa]/dashboard/security/users/types/user-info";
import { createContext, useContext, useState, ReactNode } from "react";
import { setDisplayTimeZone } from "@/lib/instants";

interface UserContextType {
  userInfo: UserInfo | null;
  setUserInfo: (user: UserInfo | null) => void;
}

const UserContext = createContext<UserContextType | null>(null);

interface UserProviderProps {
  children: ReactNode;
  initialUser: UserInfo | null;
}

export function UserProvider({ children, initialUser }: UserProviderProps) {
  const [userInfo, setUserInfo] = useState<UserInfo | null>(initialUser);
  // Zona de la sucursal de la sesión: se fija durante el render para que la primera consulta ya la use.
  setDisplayTimeZone(userInfo?.selectedBranch?.timeZone);

  return (
    <UserContext.Provider value={{ userInfo, setUserInfo }}>
      {children}
    </UserContext.Provider>
  );
}

export function useUser() {
  const context = useContext(UserContext);
  if (!context) {
    throw new Error("useUser must be used within a UserProvider");
  }
  return context;
}
