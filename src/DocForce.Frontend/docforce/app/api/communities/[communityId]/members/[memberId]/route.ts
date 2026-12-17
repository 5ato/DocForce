import { NextResponse, type NextRequest } from "next/server";
import { proxyAuthenticated } from "@/lib/server/authenticated-proxy";

export async function PATCH(
  request: NextRequest,
  {
    params,
  }: { params: Promise<{ communityId: string; memberId: string }> },
) {
  const { communityId, memberId } = await params;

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
  const roleId = record.roleId;

  if (typeof roleId !== "string" || !roleId.trim()) {
    return NextResponse.json(
      { title: "Validation", detail: "Не выбрана роль." },
      { status: 400 },
    );
  }

  return proxyAuthenticated(
    request,
    `/api/v1/communities/${encodeURIComponent(communityId)}/members/${encodeURIComponent(memberId)}`,
    { method: "PATCH", body: { roleId: roleId.trim() } },
  );
}

export async function DELETE(
  request: NextRequest,
  {
    params,
  }: { params: Promise<{ communityId: string; memberId: string }> },
) {
  const { communityId, memberId } = await params;
  return proxyAuthenticated(
    request,
    `/api/v1/communities/${encodeURIComponent(communityId)}/members/${encodeURIComponent(memberId)}`,
    { method: "DELETE" },
  );
}
