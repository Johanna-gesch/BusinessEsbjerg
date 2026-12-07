import {useNavigate} from "react-router-dom";
import {SharedCalendar} from "@/Components/CalendarComponents/SharedCalendar.tsx";
import {HolidayRequestForm} from "@/Components/RequestComponents/HolidayRequestForm.tsx";
import {getUserFromToken} from "@/auth/getUserFromToken.ts";
import {UserRole} from "@/api/Api.ts";
import {ProjectedBalance} from "@/Components/AccountComponents/ProjectedBalance.tsx";

/** Shows the shared calendar */
export function CalendarPage() {
    const navigate = useNavigate();

    const token = localStorage.getItem("token");
    const user = token ? getUserFromToken(token) : null;

    const isAccountant = user?.role === UserRole.Accountant;

    return (
        <main className="page-shell calendar-page">
            <header className="page-header">
                <div>
                    <p className="eyebrow">People and time off</p>
                    <h1>Shared calendar</h1>
                </div>
                <button
                    className="button button-secondary"
                    onClick={() => navigate(isAccountant ? "/accountant" : "/dashboard")}
                >
                    Back to {isAccountant ? "Accounting" : "Dashboard"}
                </button>
            </header>

            <ProjectedBalance />

            {!isAccountant && <HolidayRequestForm />}

            <SharedCalendar />
        </main>
    )
}