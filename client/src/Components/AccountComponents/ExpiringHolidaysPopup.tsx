import { useEffect, useState } from "react";
import apiClient from "@/services/ApiClient.ts";
import {HolidayType, type ExpiringHolidayDto } from "@/api/Api.ts";

export function ExpiringHolidaysPopup() {
    const [holidays, setHolidays] = useState<ExpiringHolidayDto[]>([]);
    const [isOpen, setIsOpen] = useState(false);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        const fetchExpiringHolidays = async () => {
            try {
                const response =
                    await apiClient.api.getExpiringHolidays
                        .accountGetExpiringHolidays();

                setHolidays(response);

                if (response.length > 0) {
                    setIsOpen(true);
                }
            } catch (err) {
                console.error("Could not fetch expiring holidays", err);
                setError("Could not load expiring holidays.");
            } finally {
                setLoading(false);
            }
        };

        fetchExpiringHolidays();
    }, []);

    if (loading || error || !isOpen || holidays.length === 0) {
        return null;
    }

    const formatDate = (date: string) =>
        new Date(date + "T00:00:00").toLocaleDateString("da-DK");

    return (
        <div className="expiring-popup-overlay">
            <section
                className="expiring-popup"
                role="dialog"
                aria-modal="true"
                aria-labelledby="expiring-popup-title"
            >
                <button
                    className="expiring-popup-close"
                    onClick={() => setIsOpen(false)}
                    aria-label={"Close popup"}
                    type={"button"}
                >
                    x
                </button>
                <h2 id="expiring-popup-title">
                    Holiday is about to expire!
                </h2>

                <p>
                    You have holiday remaining that must be used before
                    the expiry date.
                </p>

                {holidays.map((holiday, index) => (
                    <div className="expiring-holiday-item" key={index}>
                        <h3>
                            Expiry date:{" "}
                            <span className="expiry-date">
                                {formatDate(holiday.expiryDate)}
                            </span>
                        </h3>

                        <p>
                            Account:{" "}
                            {holiday.accountType === HolidayType.Week15
                                ? "First five holiday weeks"
                                : "Sixth holiday week"}
                        </p>

                        <p>
                            Remaining holiday: {holiday.remainingDays} days
                            ({holiday.remainingHours} hours)
                        </p>

                        <p>
                            Please choose your vacation before{" "}
                            {formatDate(holiday.selectionDeadline)}.
                            Otherwise your vacation will be chosen for you.
                        </p>
                    </div>
                ))}
            </section>
        </div>
    );
}
