import {useEffect, useState} from "react";
import apiClient from "@/services/ApiClient.ts";
import {HolidayType} from "@/api/Api.ts";

const MyApi = apiClient.api;

interface HolidayAccountOption {
    id: string;
    type: HolidayType;
}

export function HolidayRequestForm() {
    const [startDate, setStartDate] = useState("");
    const [endDate, setEndDate] = useState("");

    const [holidayAccountId, setHolidayAccountId] = useState("");
    const [accounts, setAccounts] = useState<HolidayAccountOption[]>([]);

    const [loadingAccounts, setLoadingAccounts] = useState(true);
    const [loading, setLoading] = useState(false);
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");

    useEffect(() => {
        async function fetchAccounts() {
            try {
                const result = await MyApi.getAccountsForUser.accountGetAccountsForUser();

                setAccounts(result);

                const firstAccount = result[0];

                if (firstAccount) {
                    setHolidayAccountId(firstAccount.id);
                }
            } catch (e) {
                console.error("Could not fetch holiday accounts:", e);
                setError("Could not load your holiday accounts.");
            } finally {
                setLoadingAccounts(false);
            }
        }

        void fetchAccounts();
    }, []);

    async function handleSubmit(e: React.FormEvent) {
        e.preventDefault();

        setMessage("");
        setError("");

        if (!holidayAccountId) {
            setError("Please select a holiday account.");
            return;
        }

        if (!startDate || !endDate) {
            setError("Please select both dates.");
            return;
        }

        if (endDate < startDate) {
            setError("The end date cannot be before the start date.");
            return;
        }

        setLoading(true);

        try {
            await MyApi.createRequest.requestCreateRequest({
                holidayAccountId,
                startDate,
                endDate,
            });

            setMessage("Your holiday request has been submitted.");
            setStartDate("");
            setEndDate("");
        } catch (e) {
            console.error("Could not submit holiday request:", e);

            if (e instanceof Response) {
                try {
                    const body = await e.clone().json();

                    setError(
                        body.detail ??
                        body.message ??
                        body.title ??
                        "Could not submit your holiday request."
                    );
                } catch {
                    setError("Could not submit your holiday request.");
                }
            } else {
                setError("Could not submit your holiday request.");
            }
        } finally {
            setLoading(false);
        }
    }

    function getAccountLabel(type: HolidayType){
        switch (type) {
            case HolidayType.Week15:
                return "First five holiday weeks";
            case HolidayType.Week6:
                return "Sixth holiday week";
            default:
                return "Holiday account";
        }
    }

    return (
        <section className="surface-card request-panel holiday-request-form-card">
            <div className="section-heading">
                <h2>Request holiday</h2>
            </div>

            <form className="holiday-request-form" onSubmit={handleSubmit}>
                <div>
                    <label htmlFor="holidayAccount">Holiday account</label>

                    <select
                        id="holidayAccount"
                        value={holidayAccountId}
                        onChange={e => setHolidayAccountId(e.target.value)}
                        disabled={loadingAccounts || accounts.length === 0}
                        required
                    >
                        <option value="" disabled>
                            Select a holiday account
                        </option>

                        {accounts.map(account => (
                            <option key={account.id} value={account.id}>
                                {getAccountLabel(account.type)}
                            </option>
                        ))}
                    </select>
                </div>
                <div>
                    <label htmlFor="startDate">Start date</label>
                    <input
                        id="startDate"
                        type="date"
                        value={startDate}
                        onChange={e => setStartDate(e.target.value)}
                        required
                    />
                </div>

                <div>
                    <label htmlFor="endDate">End date</label>
                    <input
                        id="endDate"
                        type="date"
                        value={endDate}
                        onChange={e => setEndDate(e.target.value)}
                        min={startDate || undefined}
                        required
                    />
                </div>

                <button className="button button-primary" type="submit" disabled={loading}>
                    {loading ? "Submitting..." : "Submit request"}
                </button>
            </form>

            {message && <p className="form-message form-message-success">{message}</p>}
            {error && <p className="form-message form-message-error" role="alert">{error}</p>}
        </section>
    );
}
