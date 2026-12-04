import {type Dispatch, type SetStateAction, useState} from "react";
import apiClient from "@/services/ApiClient.ts";
import {type User, UserRole} from "@/api/Api.ts";

const MyApi = apiClient.api;

type CreateUserFormProps = {
    setUsers: Dispatch<SetStateAction<User[]>>;
};

export function CreateUserForm({setUsers}: CreateUserFormProps) {

    const [usernameField, setUsernameField] = useState("");
    const [passwordField, setPasswordField] = useState("");
    const [role, setRole] = useState<UserRole>(UserRole.User);

    async function handleCreateUser() {
        try {
            await MyApi.createUser.userCreateUser({
                username: usernameField,
                password: passwordField,
                role: role,
            });

            const updatedUsers = await MyApi.getUsers.userGetUsers();

            const newUser = updatedUsers.find(
                user => user.username === usernameField
            );

            if (newUser) {
                setUsers([
                    newUser,
                    ...updatedUsers.filter(user => user.userId !== newUser.userId)
                ]);
            }

            setUsernameField("");
            setPasswordField("");
            setRole(UserRole.User);
        } catch (error) {
            console.error("Could not create user:", error);
        }
    }

    return (
        <form
            className="surface-card admin-form create-user-form"
            data-testid="create-user-form"
            onSubmit={e => {
                e.preventDefault();
                void handleCreateUser();
            }}
        >
            <h2>Create user</h2>

            <div>
                <label htmlFor="create-username">Username</label>
                <input
                    id="create-username"
                    placeholder="username"
                    value={usernameField}
                    onChange={(e) => setUsernameField(e.target.value)}
                />
            </div>

            <div>
                <label htmlFor="create-password">Password</label>
                <input
                    id="create-password"
                    type="password"
                    placeholder="password"
                    value={passwordField}
                    onChange={(e) => setPasswordField(e.target.value)}
                />
            </div>

            <div>
                <label htmlFor="create-user-role">Role</label>
                <select
                    id="create-user-role"
                    value={role}
                    onChange={(e) => setRole(Number(e.target.value) as UserRole)}
                >
                    <option value={UserRole.User}>User</option>
                    <option value={UserRole.Admin}>Admin</option>
                    <option value={UserRole.Accountant}>Accountant</option>
                </select>
            </div>

            <button className="button button-primary" type="submit">
                Save
            </button>
        </form>
    );
}
