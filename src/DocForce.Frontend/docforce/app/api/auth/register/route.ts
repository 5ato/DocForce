import { proxyAuthRequest } from "@/lib/server/auth-proxy";

export async function POST(request: Request) {
  return proxyAuthRequest(request, "/api/v1/auth/register", (input) => {
    const username = input.username;
    const password = input.password;
    const confirmPassword = input.confirmPassword;
    if (
      typeof username !== "string" ||
      typeof password !== "string" ||
      typeof confirmPassword !== "string"
    ) {
      return null;
    }
    if (!username.trim() || !password || !confirmPassword) return null;
    return {
      username: username.trim(),
      password,
      confirmPassword,
    };
  });
}
