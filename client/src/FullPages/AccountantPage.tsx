import {useNavigate} from "react-router-dom";
import {AccountOverview} from "@/Components/AccountComponents/AccountOverview.tsx";
import {HolidayRequestList} from "@/Components/RequestComponents/HolidayRequestList.tsx";
import {LogOutButton} from "@/Components/LogOutButtn.tsx";
import type {ExpiringHolidayReminderForAccountantDto} from "@/api/Api.ts";
import {useEffect, useState} from "react";
import apiClient from "@/services/ApiClient.ts";


export function AccountantPage(){
    const navigate = useNavigate();

    const [expiryReminders, setExpiryReminders] = useState<ExpiringHolidayReminderForAccountantDto[]>([]);

    const [isLoadingReminders, setIsLoadingReminders] = useState(false);

    useEffect(() => {
        const today = new Date();
        const year = today.getFullYear();

        // Check whether today is within two months of an expiry date.
        const isLeapYear =
            year % 4 === 0 && (year % 100 !== 0 || year % 400 === 0);

        // javascript starts months at 0, so this is from 31st October to 31st December
        const decemberStart = new Date(year, 9, 31);
        const decemberEnd = new Date(year, 11, 31);

        // javascript starts months at 0, so this is from 29th or 28th February to 30th April
        const aprilStart = new Date(year, 1, isLeapYear ? 29 : 28);
        const aprilEnd = new Date(year, 3, 30);

        const isWithinExpiryPeriod =
            (today >= decemberStart && today <= decemberEnd) ||
            (today >= aprilStart && today <= aprilEnd);

        // Do not fetch reminders outside the expiry periods.
        if (!isWithinExpiryPeriod) {
            return;
        }

        async function fetchExpiryReminders() {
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
        }

        fetchExpiryReminders();
    }, []);

    return (
        <main className="page-shell accountant-page">
            <header className="page-header">
                <div>
                    <p className="eyebrow">Team overview</p>
                    <h1>Accounting</h1>
                </div>
                <nav className="dashboard-actions" aria-label="Main navigation">

                    <button className="button button-secondary" onClick={() => navigate("/sharedcalendar")}>
                        Shared Calendar
                    </button>

                    <LogOutButton />
                </nav>
            </header>

            {isLoadingReminders ? (
                <p>Loading holiday expiry reminders...</p>
            ) : expiryReminders.length > 0 ? (
                <section className="holiday-expiry-reminder">
                    <h2>Upcoming holiday expiry</h2>

                    <p>
                        The following employees still have unused holiday
                        that is approaching its expiry date:
                    </p>

                    <p>
                        {expiryReminders.map((reminder) => (
                            <p key={`${reminder.userId}-${reminder.expiryDate}`}>
                                <b>{reminder.userName}</b>
                                {" – "}
                                {reminder.remainingDays} days
                                {" ("}
                                {reminder.remainingHours} hours)
                                {" – Expires: "}
                                {new Date(
                                    reminder.expiryDate + "T00:00:00"
                                ).toLocaleDateString("da-DK")}
                            </p>
                        ))}
                    </p>
                </section>
            ) : null}

            <HolidayRequestList/>
            <AccountOverview/>

        </main>
    );
}
