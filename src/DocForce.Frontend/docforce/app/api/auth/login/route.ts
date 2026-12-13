import { proxyAuthRequest } from "@/lib/server/auth-proxy";

export async function POST(request: Request) {
  return proxyAuthRequest(request, "/api/v1/auth/login", (input) => {
    const username = input.username;
    const password = input.password;
    if (typeof username !== "string" || typeof password !== "string") {
      return null;
    }
    if (!username.trim() || !password) return null;
    return { username: username.trim(), password };
  });
}
