import { useState } from "react";
import type { LoggedInUser } from "@/Interfaces/LoggedInUser.tsx";
import { TransactionHistory } from "@/Components/TransactionHistory.tsx";
import {useNavigate} from "react-router-dom";

export function TransactionLogs() {
    const navigate = useNavigate();
    const [user] = useState<LoggedInUser | null>(() => {
        const savedUser = localStorage.getItem("loggedInUser");
        return savedUser ? JSON.parse(savedUser) : null;
    });

    if (!user) {
        return (
            <main className="page-shell">
                <p className="notice-card">You must be logged in.</p>
            </main>
        );
    }

    return (
        <main className="page-shell">
            <header className="dashboard-header">
                <h1>Transactions</h1>
                <button
                    className="button button-secondary"
                    onClick={() => navigate("/dashboard")}
                >
                    Back to Dashboard
                </button>
            </header>

            <section className="dashboard-transactions surface-card">
                <TransactionHistory userId={user.userId} />
            </section>
        </main>
    );
}
