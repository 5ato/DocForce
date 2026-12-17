import { NextResponse, type NextRequest } from "next/server";
import {
  proxyAuthenticated,
  proxyAuthenticatedGet,
} from "@/lib/server/authenticated-proxy";

export async function GET(
  request: NextRequest,
  { params }: { params: Promise<{ communityId: string }> },
) {
  const { communityId } = await params;
  return proxyAuthenticatedGet(
    request,
    `/api/v1/communities/${encodeURIComponent(communityId)}`,
  );
}

export async function PATCH(
  request: NextRequest,
  { params }: { params: Promise<{ communityId: string }> },
) {
  const { communityId } = await params;

  let input: unknown;
  try {
    input = await request.json();
  } catch {
    return NextResponse.json(
      { title: "Validation", detail: "Некорректный запрос." },
      { status: 400 },
    );
  }

  const record =
    typeof input === "object" && input !== null
      ? (input as Record<string, unknown>)
      : {};
  const name = record.name;

  if (typeof name !== "string" || !name.trim()) {
    return NextResponse.json(
      { title: "Validation", detail: "Укажите название сообщества." },
      { status: 400 },
    );
  }

  return proxyAuthenticated(
    request,
    `/api/v1/communities/${encodeURIComponent(communityId)}`,
    { method: "PATCH", body: { name: name.trim() } },
  );
}

export async function DELETE(
  request: NextRequest,
  { params }: { params: Promise<{ communityId: string }> },
) {
  const { communityId } = await params;
  return proxyAuthenticated(
    request,
    `/api/v1/communities/${encodeURIComponent(communityId)}`,
    { method: "DELETE" },
  );
}
