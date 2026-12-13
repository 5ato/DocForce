import { NextResponse, type NextRequest } from "next/server";
import {
  proxyAuthenticated,
  proxyAuthenticatedGet,
} from "@/lib/server/authenticated-proxy";

export async function GET(request: NextRequest) {
  return proxyAuthenticatedGet(request, "/api/v1/communities", [
    "page",
    "pageSize",
  ]);
}

export async function POST(request: NextRequest) {
  let input: unknown;
  try {
    input = await request.json();
  } catch {
    return NextResponse.json(
      { title: "Validation", detail: "Некорректный запрос." },
      { status: 400 },
    );
  }

  const name =
    typeof input === "object" && input !== null
      ? (input as Record<string, unknown>).name
      : undefined;

  if (typeof name !== "string" || !name.trim()) {
    return NextResponse.json(
      { title: "Validation", detail: "Укажите название сообщества." },
      { status: 400 },
    );
  }

  return proxyAuthenticated(request, "/api/v1/communities", {
    method: "POST",
    body: { name: name.trim() },
  });
}
