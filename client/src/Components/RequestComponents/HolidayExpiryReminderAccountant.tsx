import {useCallback, useEffect, useState} from "react";
import {
    HolidayType,
    type HolidayAccount,
    type ExpiringHolidayReminderForAccountantDto,
} from "@/api/Api.ts";
import apiClient from "@/services/ApiClient.ts";

const MyApi = apiClient.api;

// Checks if today is inside one of the periods where reminders are shown.
function isWithinExpiryPeriod(): boolean {
    const today = new Date();
    today.setHours(0, 0, 0, 0);

    const year = today.getFullYear();

    const isLeapYear =
        year % 4 === 0 && (year % 100 !== 0 || year % 400 === 0);

    // October 31 – December 31.
    const decemberStart = new Date(year, 9, 31);
    const decemberEnd = new Date(year, 11, 31);

    // February 28/29 – April 30.
    const aprilStart = new Date(year, 1, isLeapYear ? 29 : 28);
    const aprilEnd = new Date(year, 3, 30);

    return (
        (today >= decemberStart && today <= decemberEnd) ||
        (today >= aprilStart && today <= aprilEnd)
    );
}

export function HolidayExpiryReminderAccountant() {
    const [expiryReminders, setExpiryReminders] =
        useState<ExpiringHolidayReminderForAccountantDto[]>([]);

    const [isLoadingReminders, setIsLoadingReminders] = useState(isWithinExpiryPeriod);
    const [selectedReminder, setSelectedReminder] =
        useState<ExpiringHolidayReminderForAccountantDto | null>(null);

    const [accounts, setAccounts] = useState<HolidayAccount[]>([]);
    const [holidayAccountId, setHolidayAccountId] = useState("");
    const [isLoadingAccounts, setIsLoadingAccounts] = useState(false);

    const [startDate, setStartDate] = useState("");
    const [endDate, setEndDate] = useState("");

    const [isSaving, setIsSaving] = useState(false);
    const [errorMessage, setErrorMessage] = useState("");
    const [successMessage, setSuccessMessage] = useState("");

    // Fetch the reminders from the backend.
    const fetchExpiryReminders = useCallback(async () => {
        setIsLoadingReminders(true);

        try {
            const reminders =
                await apiClient.api.getHolidayExpiryReminders
                    .accountGetHolidayExpiryReminders();

            setExpiryReminders(reminders);
        } catch (error) {
            console.error("Could not fetch holiday expiry reminders:", error);
        } finally {
            setIsLoadingReminders(false);
        }
    }, []);

    useEffect(() => {
        if (isWithinExpiryPeriod()) {
            void fetchExpiryReminders();
        }
    }, [fetchExpiryReminders]);

    // Fetch the selected employee's holiday accounts.
    async function fetchEmployeeAccounts(userId: string) {
        setIsLoadingAccounts(true);
        setAccounts([]);
        setHolidayAccountId("");

        try {
            const result =
                await MyApi.getAccountsForUser
                    .accountGetAccountsForUser();

            setAccounts(result);

            const firstAccount = result[0];

            if (firstAccount) {
                setHolidayAccountId(firstAccount.id);
            }
        } catch (error) {
            console.error("Could not fetch employee accounts:", error);
            setErrorMessage("Could not load the employee's holiday accounts.");
        } finally {
            setIsLoadingAccounts(false);
        }
    }

    // Open the popup for the selected employee.
    function openSchedulePopup(
        reminder: ExpiringHolidayReminderForAccountantDto
    ) {
        setSelectedReminder(reminder);
        setStartDate("");
        setEndDate("");
        setErrorMessage("");
        setSuccessMessage("");

        void fetchEmployeeAccounts(reminder.userId);
    }

    function closeSchedulePopup() {
        if (isSaving) return;

        setSelectedReminder(null);
        setAccounts([]);
        setHolidayAccountId("");
        setErrorMessage("");
    }

    function getAccountLabel(type: HolidayType) {
        switch (type) {
            case HolidayType.Week15:
                return "First five holiday weeks";
            case HolidayType.Week6:
                return "Sixth holiday week";
            default:
                return "Holiday account";
        }
    }

    // Create an approved holiday for the selected employee.
    async function handleScheduleHoliday() {
        if (!selectedReminder) return;

        if (!holidayAccountId) {
            setErrorMessage("Please select a holiday account.");
            return;
        }

        if (!startDate || !endDate) {
            setErrorMessage("Please select both dates.");
            return;
        }

        if (startDate > endDate) {
            setErrorMessage("The start date must be before the end date.");
            return;
        }

        setIsSaving(true);
        setErrorMessage("");

        try {
            await apiClient.api.createHolidayForUser
                .requestCreateHolidayForUser(
                    {userId: selectedReminder.userId},
                    {holidayAccountId, startDate, endDate}
                );

            setSelectedReminder(null);
            setAccounts([]);
            setHolidayAccountId("");
            setSuccessMessage(
                `Holiday successfully scheduled for ${selectedReminder.userName}.`
            );

            // Refresh the reminders after scheduling.
            await fetchExpiryReminders();
        } catch (error) {
            console.error("Could not schedule holiday:", error);
            setErrorMessage(
                "Could not schedule the holiday. Please check the dates and the employee's holiday balance."
            );
        } finally {
            setIsSaving(false);
        }
    }

    return (
        <section
            className={`holiday-expiry-reminder${isLoadingReminders || expiryReminders.length > 0 || successMessage ? " surface-card" : ""}${isLoadingReminders ? " is-loading" : ""}`}>
            {isLoadingReminders ? (
                <p className="empty-state">Loading holiday expiry reminders...</p>
            ) : expiryReminders.length > 0 ? (
                <>
                    <h2 className="expiry-heading">Upcoming holiday expiry</h2>

                    <p>
                        The following employees still have unused holiday
                        that is approaching its expiry date:
                    </p>

                    <div className="holiday-expiry-list">
                        {expiryReminders.map((reminder) => (
                            <div
                                className="holiday-expiry-item"
                                key={`${reminder.userId}-${reminder.expiryDate}`}
                            >
                                <div className="holiday-expiry-copy">
                                    <b>{reminder.userName}</b>
                                    {" – "}
                                    {reminder.accountType === HolidayType.Week15
                                        ? "First five holiday weeks"
                                        : "Sixth holiday week"}
                                    {reminder.remainingDays} days
                                    {" ("}
                                    {reminder.remainingHours} hours)
                                    {" – Expires: "}
                                    <span className="expiry-date">
                                        {new Date(
                                            reminder.expiryDate + "T00:00:00"
                                        ).toLocaleDateString("da-DK")}
                                    </span>
                                </div>

                                <button
                                    className="button button-secondary"
                                    onClick={() => openSchedulePopup(reminder)}
                                >
                                    Schedule holiday
                                </button>
                            </div>
                        ))}
                    </div>
                </>
            ) : null}

            {successMessage && (
                <p className="success-message">{successMessage}</p>
            )}

            {selectedReminder && (
                <div
                    className="modal-backdrop"
                    onClick={closeSchedulePopup}
                >
                    <div
                        className="schedule-holiday-modal"
                        role="dialog"
                        aria-modal="true"
                        aria-labelledby="schedule-holiday-title"
                        onClick={(event) => event.stopPropagation()}
                    >
                        <h2 id="schedule-holiday-title">
                            Schedule holiday
                        </h2>

                        <p>
                            Select a holiday period for{" "}
                            <b>{selectedReminder.userName}</b>.
                        </p>

                        <form
                            onSubmit={(event) => {
                                event.preventDefault();
                                void handleScheduleHoliday();
                            }}
                        >
                            <label htmlFor="holidayAccount">
                                Holiday account
                            </label>

                            <select
                                id="holidayAccount"
                                value={holidayAccountId}
                                onChange={(event) =>
                                    setHolidayAccountId(event.target.value)
                                }
                                disabled={
                                    isLoadingAccounts ||
                                    accounts.length === 0
                                }
                                required
                            >
                                <option value="" disabled>
                                    Select a holiday account
                                </option>

                                {accounts.map((account) => (
                                    <option
                                        key={account.id}
                                        value={account.id}
                                    >
                                        {getAccountLabel(account.type)}
                                    </option>
                                ))}
                            </select>

                            {isLoadingAccounts && (
                                <p>Loading employee accounts...</p>
                            )}

                            <label htmlFor="startDate">
                                Start date
                            </label>

                            <input
                                id="startDate"
                                type="date"
                                value={startDate}
                                onChange={(event) =>
                                    setStartDate(event.target.value)
                                }
                                required
                            />

                            <label htmlFor="endDate">
                                End date
                            </label>

                            <input
                                id="endDate"
                                type="date"
                                value={endDate}
                                onChange={(event) =>
                                    setEndDate(event.target.value)
                                }
                                min={startDate || undefined}
                                required
                            />

                            {errorMessage && (
                                <p className="error-message">
                                    {errorMessage}
                                </p>
                            )}

                            <div className="modal-actions">
                                <button
                                    type="button"
                                    className="button button-secondary"
                                    onClick={closeSchedulePopup}
                                    disabled={isSaving}
                                >
                                    Cancel
                                </button>

                                <button
                                    type="submit"
                                    className="button button-primary"
                                    disabled={isSaving}
                                >
                                    {isSaving
                                        ? "Scheduling..."
                                        : "Confirm holiday"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </section>
    );
}
