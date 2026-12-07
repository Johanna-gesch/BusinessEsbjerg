import {useState} from "react";
import {HolidayType, type ProjectedBalanceDto} from "@/api/Api.ts";
import apiClient from "@/services/ApiClient.ts";

const MyApi = apiClient.api;

export function ProjectedBalance() {
    const [date, setDate] = useState("");
    const [projectedBalance, setProjectedBalance] =
        useState<ProjectedBalanceDto | null>(null);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState("");

    async function handleDateChange(value: string) {
        setDate(value);
        setProjectedBalance(null);
        setError("");

        if (!value) return;

        try {
            setLoading(true);

            const result = await MyApi.getProjectedBalance.accountGetProjectedBalance({
                checkpoint: value,
            });

            setProjectedBalance(result);
        } catch {
            setError("Could not retrieve projected balance.");
        } finally {
            setLoading(false);
        }
    }

    return (
        <section className="surface-card projected-balance">
            <h2>Projected holiday balance</h2>

            <label htmlFor="projected-date">
                Select a date:
            </label>

            <input
                id="projected-date"
                type="date"
                value={date}
                onChange={(e) => handleDateChange(e.target.value)}
            />

            {loading && <p className="empty-state">Calculating balance...</p>}

            {error && <p className="form-message form-message-error">{error}</p>}

            {projectedBalance !== null && (
                <div className="projected-balance-results">

                    <p className="projected-balance-total">
                        Total projected balance:{" "}
                        {projectedBalance.balanceHours.toFixed(2)} hours
                        ({(projectedBalance.balanceHours / 7.4).toFixed(2)} days)
                    </p>

                    <div className="projected-account-balances">
                        <div>
                            <h4>First five holiday weeks</h4>
                            <p>
                                {projectedBalance.week1_5BalanceHours.toFixed(2)} hours
                                ({(projectedBalance.week1_5BalanceHours / projectedBalance.averageDailyHours).toFixed(2)} days)
                            </p>
                        </div>

                        <div>
                            <h4>Sixth holiday week</h4>
                            <p>
                                {projectedBalance.week6BalanceHours.toFixed(2)} hours
                                ({(projectedBalance.week6BalanceHours / projectedBalance.averageDailyHours).toFixed(2)} days)
                            </p>
                        </div>
                    </div>

                    {projectedBalance.upcomingReservations.length > 0 && (
                        <div className="projected-reservations">
                            <h4>Upcoming approved holidays</h4>

                            {projectedBalance.upcomingReservations.map((reservation) => (
                                <div
                                    className="projected-reservation"
                                    key={reservation.requestId}
                                >
                                    {reservation.accountType !== null &&
                                        reservation.accountType !== undefined && (
                                            <p>
                                                Account: {reservation.accountType === HolidayType.Week15
                                                ? "First five holiday weeks"
                                                : "Sixth holiday week"}
                                            </p>
                                        )}

                                    <p>
                                        {reservation.startDate} – {reservation.endDate}
                                    </p>
                                    <p>
                                        Reserved: {reservation.reservedHours.toFixed(2)} hours
                                        ({(reservation.reservedHours / 7.4).toFixed(2)} days)
                                    </p>
                                </div>
                            ))}
                        </div>
                    )}
                </div>
            )}
        </section>
    );
}