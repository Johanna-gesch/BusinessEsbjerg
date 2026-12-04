import type { ReactNode } from "react";
import { Navigate } from "react-router-dom";
import { UserRole } from "@/api/Api.ts";
import type { LoggedInUser } from "@/Interfaces/LoggedInUser.tsx";

type RequireRoleProps = {
    roles: UserRole[];
    children: ReactNode;
};

export function RequireRole({ roles, children }: RequireRoleProps) {
    let user: LoggedInUser | null = null;

    try {
        const savedUser = localStorage.getItem("loggedInUser");
        user = savedUser ? JSON.parse(savedUser) : null;
    } catch {
        user = null;
    }

    if (!user) {
        return <Navigate to="/" replace />;
    }

    if (!roles.includes(user.role)) {
        const destination =
            user.role === UserRole.Accountant ? "/accountant" : "/dashboard";

        return <Navigate to={destination} replace />;
    }

    return <>{children}</>;
}