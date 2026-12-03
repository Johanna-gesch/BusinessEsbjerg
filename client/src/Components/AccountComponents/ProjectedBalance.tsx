import { useState } from "react";
import apiClient from "@/services/ApiClient.ts";

const MyApi = apiClient.api;

export function ProjectedBalance() {
    const [date, setDate] = useState("");
    const [balance, setBalance] = useState<number | null>(null);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState("");

    async function handleDateChange(value: string) {
        setDate(value);
        setBalance(null);
        setError("");

        if (!value) return;

        try {
            setLoading(true);

            const result = await MyApi.getProjectedBalance.accountGetProjectedBalance({
                checkpoint: value,
            });

            setBalance(result);
        } catch {
            setError("Could not retrieve projected balance.");
        } finally {
            setLoading(false);
        }
    }

    return (
        <div>
            <h3>Projected holiday balance</h3>

            <label htmlFor="projected-date">
                Select a date:
            </label>

            <input
                id="projected-date"
                type="date"
                value={date}
                onChange={(e) => handleDateChange(e.target.value)}
            />

            {loading && <p>Calculating balance...</p>}

            {error && <p>{error}</p>}

            {balance !== null && (
                <p>
                    Projected balance: {balance.toFixed(2)} hours
                    ({(balance / 7.4).toFixed(2)} days)
                </p>
            )}
        </div>
    );
}