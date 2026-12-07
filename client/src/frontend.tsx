/**
 * This file is the entry point for the React app, it sets up the root
 * element and renders the App component to the DOM.
 *
 * It is included in `src/index.html`.
 */

import { StrictMode } from "react";
import "./index.css";
import { createRoot } from "react-dom/client";
import {createBrowserRouter, RouterProvider} from "react-router-dom"
import {AdminPage} from "@/FullPages/AdminPage.tsx";
import LoginPage from "@/FullPages/LoginPage.tsx";
import {Dashboard} from "@/FullPages/Dashboard.tsx";
import {CalendarPage} from "@/FullPages/CalendarPage.tsx";
import {AccountantPage} from "@/FullPages/AccountantPage.tsx";
import {RequireRole} from "@/Components/RequireRole.tsx";
import {UserRole} from "@/api/Api.ts";
import {TransactionLogs} from "@/FullPages/TransactionLogs.tsx";

const router = createBrowserRouter([
    {
        path: "/", element:<LoginPage/>,
    },
    {
        path: "/admin",
        element: (
            <RequireRole roles={[UserRole.Admin]}>
                <AdminPage />
            </RequireRole>
        )
    },
    {
        path: "/dashboard",
        element: (
            <RequireRole roles={[UserRole.User, UserRole.Admin]}>
                <Dashboard />
            </RequireRole>
        )
    },
    {
        path: "/sharedcalendar",
        element: (
            <RequireRole roles={[UserRole.User, UserRole.Admin]}>
                <CalendarPage />
            </RequireRole>
        )
    },
    {
        path: "/accountant",
        element: (
            <RequireRole roles={[UserRole.Accountant]}>
                <AccountantPage />
            </RequireRole>
        )
    },
    {
        path: "/transactions",
        element: (
            <RequireRole roles={[UserRole.User, UserRole.Admin]}>
                <TransactionLogs />
            </RequireRole>
        )
    }
]);

const elem = document.getElementById("root")!;
const app = (
  <StrictMode>
      <RouterProvider router={router}/>
  </StrictMode>
);

const root = createRoot(elem);
root.render(app);
