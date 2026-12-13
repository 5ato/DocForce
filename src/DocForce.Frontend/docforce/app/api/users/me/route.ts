import { NextResponse, type NextRequest } from "next/server";
import {
  proxyAuthenticated,
  proxyAuthenticatedGet,
} from "@/lib/server/authenticated-proxy";

export async function GET(request: NextRequest) {
  return proxyAuthenticatedGet(request, "/api/v1/users/me");
}

export async function PATCH(request: NextRequest) {
  let input: unknown;
  try {
    input = await request.json();
  } catch {
    return NextResponse.json(
      { title: "Validation", detail: "Некорректный запрос." },
      { status: 400 },
    );
  }

  const username =
    typeof input === "object" && input !== null
      ? (input as Record<string, unknown>).username
      : undefined;

  if (typeof username !== "string" || !username.trim()) {
    return NextResponse.json(
      { title: "Validation", detail: "Укажите имя пользователя." },
      { status: 400 },
    );
  }

  return proxyAuthenticated(request, "/api/v1/users/me", {
    method: "PATCH",
    body: { username: username.trim() },
  });
}
