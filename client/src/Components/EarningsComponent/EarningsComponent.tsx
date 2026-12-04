
import {type FormEvent, useEffect, useState} from "react";
import apiClient from "@/services/ApiClient.ts";
import type {UserEarningsDto, HolidayAccount, TransferOptionDto} from "@/api/Api.ts";
import {HolidayType} from "@/api/Api.ts";
import type {LoggedInUser} from "@/Interfaces/LoggedInUser.tsx";

type EarningsProps = {
    user: LoggedInUser;
    onTransferCreated: () => void;

};

type AvailableBalances = {
    week1_5Hours: number;
    week6Hours: number;
};

function getLocalDate(): string {
    const today = new Date();

    const year = today.getFullYear();
    const month = String(today.getMonth() + 1).padStart(2, "0");
    const day = String(today.getDate()).padStart(2, "0");

    return `${year}-${month}-${day}`;
}

export function EarningsComponent({user, onTransferCreated}: EarningsProps) {

    const [earnings, setEarnings] = useState<UserEarningsDto | null>(null);
    const [balances, setBalances] = useState<AvailableBalances | null>(null);
    const [loadingEarnings, setLoadingEarnings] = useState(true);
    const [earningsError, setEarningsError] = useState("");
    const [transferOption, setTransferOption] = useState<TransferOptionDto | null>(null);
    const [transferDays, setTransferDays] = useState(1);
    const [loadingTransferOption, setLoadingTransferOption] = useState(true);
    const [submittingTransfer, setSubmittingTransfer] = useState(false);
    const [transferMessage, setTransferMessage] = useState("");
    const [transferError, setTransferError] = useState("");

    useEffect(() => {
        let active = true;

        const api = apiClient.api;
        const date = getLocalDate();

        Promise.all([
            api.getEarningsForUser
                .earningGetEarningsForUser({userId: user.userId}),

            api.getAccountsForUser
                .accountGetAccountsForUser({userId: user.userId})
        ])
            .then(async ([earningsResult, accounts]: [UserEarningsDto, HolidayAccount[]]) => {

                const balanceResults = await Promise.all(
                    accounts.map(async account => ({
                        type: account.type,
                        balance: await api.getAvailableBalance
                            .accountGetAvailableBalance({
                                accountId: account.id,
                                date
                            })
                    }))
                );

                if (!active) return;

                const result: AvailableBalances = {
                    week1_5Hours: 0,
                    week6Hours: 0
                };

                balanceResults.forEach(item => {
                    if (item.type === HolidayType.Week15) {
                        result.week1_5Hours = item.balance;
                    } else if (item.type === HolidayType.Week6) {
                        result.week6Hours = item.balance;
                    }
                });

                setEarnings(earningsResult);
                setBalances(result);
            })
            .catch(error => {
                console.error("Could not load holiday balance", error);

                if (active) {
                    setEarningsError("Could not load holiday balance");
                }
            })
            .finally(() => {
                if (active) {
                    setLoadingEarnings(false);
                }
            });

        return () => {
            active = false;
        };
    }, [user.userId]);

    useEffect(() => {
        let active = true;

        apiClient.api.getTransferOption
            .transferGetTransferOption()
            .then((option) => {
                if (!active) return;

                setTransferOption(option);
                setTransferDays(option.maxDays > 0 ? 1 : 0);
            })
            .catch((error) => {
                console.error("Could not load transfer options", error);

                if (active) {
                    setTransferError("Could not load transfer options.");
                }
            })
            .finally(() => {
                if (active) {
                    setLoadingTransferOption(false);
                }
            });

        return () => {
            active = false;
        };
    }, [user.userId]);

    async function submitTransferRequest(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!transferOption || transferDays < 1) return;

        setSubmittingTransfer(true);
        setTransferError("");
        setTransferMessage("");

        try {
            await apiClient.api.createTransferRequest
                .transferCreateTransferRequest({days: transferDays});

            setTransferMessage("Your transfer request was submitted.");
            setTransferOption({...transferOption, maxDays: 0});
            setTransferDays(0);
            onTransferCreated();
        } catch (error) {
            console.error("Could not submit transfer request", error);
            setTransferError("Could not submit your transfer request.");
        } finally {
            setSubmittingTransfer(false);
        }
    }

    return (
        <div className="earnings-section">
            <section className="holiday-balance">
                <h2>Your available holidays</h2>

                {loadingEarnings && (
                    <p className="empty-state">Loading holiday balance...</p>
                )}

                {earningsError && (
                    <p className="form-message form-message-error">
                        {earningsError}
                    </p>
                )}

                {!loadingEarnings && !earningsError && earnings && balances && (
                    <div className="holiday-balance-grid">
                        <div className="holiday-balance-card">
                            <h3>Holiday weeks 1–5</h3>

                            <p className="holiday-days">
                                {earnings.availableWeek1_5Days > 0
                                    ? (
                                        balances.week1_5Hours /
                                        (earnings.availableWeek1_5Hours /
                                            earnings.availableWeek1_5Days)
                                    ).toFixed(2)
                                    : "0.00"}
                                <span> days</span>
                            </p>

                            <p>Corresponding to:</p>
                            <p className="holiday-hours">
                                {balances.week1_5Hours.toFixed(2)} hours
                            </p>
                        </div>

                        <div className="holiday-balance-card">
                            <h3>Holiday week 6</h3>

                            <p className="holiday-days">
                                {earnings.availableWeek6Days > 0
                                    ? (
                                        balances.week6Hours /
                                        (earnings.availableWeek6Hours /
                                            earnings.availableWeek6Days)
                                    ).toFixed(2)
                                    : "0.00"}
                                <span> days</span>
                            </p>

                            <p>Corresponding to:</p>
                            <p className="holiday-hours">
                                {balances.week6Hours.toFixed(2)} hours
                            </p>
                        </div>
                    </div>
                )}

                <div className="transfer-request">
                    <h3 className="transfer-request-heading">Carry holiday into next year</h3>

                    {loadingTransferOption && (
                        <p className="empty-state">Loading transfer options...</p>
                    )}

                    {transferError && (
                        <p className="form-message form-message-error" role="alert">
                            {transferError}
                        </p>
                    )}

                    {transferMessage && (
                        <p className="form-message form-message-success" role="status">
                            {transferMessage}
                        </p>
                    )}

                    {!loadingTransferOption &&
                        transferOption &&
                        transferOption.maxDays === 0 && (
                            <p className="empty-state">
                                There is nothing to transfer right now, or you already have a request for this period.
                            </p>
                        )}

                    {!loadingTransferOption &&
                        transferOption &&
                        transferOption.maxDays > 0 && (
                            <form className="transfer-request-form" onSubmit={submitTransferRequest}>
                                <label htmlFor="transfer-days">
                                    Choose whole days to transfer (maximum{" "}
                                    {transferOption.maxDays})
                                </label>

                                <select
                                    id="transfer-days"
                                    value={transferDays}
                                    onChange={(event) =>
                                        setTransferDays(Number(event.target.value))
                                    }
                                    disabled={submittingTransfer}
                                >
                                    {Array.from(
                                        {length: transferOption.maxDays},
                                        (_, index) => index + 1
                                    ).map((days) => (
                                        <option key={days} value={days}>
                                            {days} {days === 1 ? "day" : "days"}
                                        </option>
                                    ))}
                                </select>

                                <p className="transfer-hours-summary">
                                    This will transfer{" "}
                                    {(transferDays * transferOption.hoursPerDay).toFixed(2)} hours.
                                </p>

                                <button
                                    className="button button-primary"
                                    type="submit"
                                    disabled={submittingTransfer}
                                >
                                    {submittingTransfer
                                        ? "Submitting..."
                                        : "Request transfer"}
                                </button>
                            </form>
                        )}
                </div>
            </section>
        </div>
    );
}
