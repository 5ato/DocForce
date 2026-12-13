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
    `/api/v1/communities/${encodeURIComponent(communityId)}/documents`,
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
  const slug = record.slug;
  const title = record.title;
  const content = record.content;

  if (
    typeof slug !== "string" ||
    typeof title !== "string" ||
    typeof content !== "string" ||
    !slug.trim() ||
    !title.trim() ||
    !content.trim()
  ) {
    return NextResponse.json(
      { title: "Validation", detail: "Заполните все обязательные поля." },
      { status: 400 },
    );
  }

  return proxyAuthenticated(
    request,
    `/api/v1/communities/${encodeURIComponent(communityId)}/documents`,
    {
      method: "POST",
      body: {
        slug: slug.trim().toLowerCase(),
        title: title.trim(),
        content,
      },
    },
  );
}
