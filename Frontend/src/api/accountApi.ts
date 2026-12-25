import { IDENTITY_URL } from "./authApi";
import { sendJson } from "./http";

export function changePassword(params: { currentPassword: string; newPassword: string }): Promise<void> {
    return sendJson(`${IDENTITY_URL}/api/auth/change-password`, "POST", params);
}
