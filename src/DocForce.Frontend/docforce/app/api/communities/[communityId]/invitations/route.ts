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
    `/api/v1/communities/${encodeURIComponent(communityId)}/invitations`,
    ["page", "pageSize"],
  );
}

export async function POST(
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
  const roleId = record.roleId;
  const expiresAt = record.expiresAt;
  const maxUses = record.maxUses;

  const maxUsesNumber =
    typeof maxUses === "number"
      ? maxUses
      : typeof maxUses === "string" && maxUses.trim()
        ? Number(maxUses)
        : null;

  if (
    typeof roleId !== "string" ||
    !roleId.trim() ||
    (expiresAt !== null &&
      expiresAt !== undefined &&
      typeof expiresAt !== "string") ||
    (maxUses !== null &&
      maxUses !== undefined &&
      (maxUsesNumber === null ||
        !Number.isInteger(maxUsesNumber) ||
        maxUsesNumber < 1))
  ) {
    return NextResponse.json(
      { title: "Validation", detail: "Проверьте параметры приглашения." },
      { status: 400 },
    );
  }

  return proxyAuthenticated(
    request,
    `/api/v1/communities/${encodeURIComponent(communityId)}/invitations`,
    {
      method: "POST",
      body: {
        roleId: roleId.trim(),
        expiresAt:
          typeof expiresAt === "string" && expiresAt.trim()
            ? expiresAt.trim()
            : null,
        maxUses: maxUsesNumber,
      },
    },
  );
}
