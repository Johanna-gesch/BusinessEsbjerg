
import { Api } from "@/api/Api.ts";

const apiBaseUrl =
    window.location.hostname === "localhost" ||
    window.location.hostname === "127.0.0.1"
        ? "http://localhost:5178"
        : "https://holidayplanner-api.fly.dev";

class ApiClient {
    public api;

    constructor() {
        this.api = new Api<string | null>({
            baseUrl: apiBaseUrl,

            securityWorker: (token) => {
                if (!token) {
                    return {};
                }

                return {
                    headers: {
                        Authorization: `Bearer ${token}`,
                    },
                };
            },
        });

        this.api.setSecurityData(localStorage.getItem("token"));
    }
}

export default new ApiClient();
