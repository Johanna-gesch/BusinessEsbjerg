import { useCallback, useEffect, useState } from "react";
import type { ExpiringHolidayReminderForAccountantDto } from "@/api/Api.ts";
import apiClient from "@/services/ApiClient.ts";

export function HolidayExpiryReminderAccountant() {
    const [expiryReminders, setExpiryReminders] =
        useState<ExpiringHolidayReminderForAccountantDto[]>([]);

    const [isLoadingReminders, setIsLoadingReminders] = useState(false);
    const [selectedReminder, setSelectedReminder] =
        useState<ExpiringHolidayReminderForAccountantDto | null>(null);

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

        const isWithinExpiryPeriod =
            (today >= decemberStart && today <= decemberEnd) ||
            (today >= aprilStart && today <= aprilEnd);

        if (isWithinExpiryPeriod) {
            void fetchExpiryReminders();
        }
    }, [fetchExpiryReminders]);

    // Open the popup for the selected employee.
    function openSchedulePopup(
        reminder: ExpiringHolidayReminderForAccountantDto
    ) {
        setSelectedReminder(reminder);
        setStartDate("");
        setEndDate("");
        setErrorMessage("");
        setSuccessMessage("");
    }

    function closeSchedulePopup() {
        if (isSaving) return;

        setSelectedReminder(null);
        setErrorMessage("");
    }

    // Create an approved holiday for the selected employee.
    async function handleScheduleHoliday() {
        if (!selectedReminder) return;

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
                    { userId: selectedReminder.userId },
                    { startDate, endDate }
                );

            setSelectedReminder(null);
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
        <section className={`holiday-expiry-reminder${isLoadingReminders || expiryReminders.length > 0 || successMessage ? " surface-card" : ""}`}>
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
