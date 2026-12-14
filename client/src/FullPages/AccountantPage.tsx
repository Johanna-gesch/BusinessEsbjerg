import {useNavigate} from "react-router-dom";
import {AccountOverview} from "@/Components/AccountComponents/AccountOverview.tsx";
import {HolidayRequestList} from "@/Components/RequestComponents/HolidayRequestList.tsx";
import {LogOutButton} from "@/Components/LogOutButtn.tsx";
import { HolidayExpiryReminderAccountant } from "@/Components/RequestComponents/HolidayExpiryReminderAccountant.tsx";




export function AccountantPage(){
    const navigate = useNavigate();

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

            <HolidayRequestList/>
            <AccountOverview/>
            <HolidayExpiryReminderAccountant />
            
        </main>
    );
}
