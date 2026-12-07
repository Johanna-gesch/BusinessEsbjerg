import { useState } from "react";
import type { LoggedInUser } from "@/Interfaces/LoggedInUser.tsx";
import { TransactionHistory } from "@/Components/TransactionHistory.tsx";

export function TransactionLogs() {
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
            </header>

            <section className="dashboard-transactions surface-card">
                <TransactionHistory userId={user.userId} />
            </section>
        </main>
    );
}
