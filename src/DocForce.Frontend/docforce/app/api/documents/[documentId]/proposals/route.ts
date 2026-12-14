import { NextResponse, type NextRequest } from "next/server";
import {
  proxyAuthenticated,
  proxyAuthenticatedGet,
} from "@/lib/server/authenticated-proxy";

export async function GET(
  request: NextRequest,
  { params }: { params: Promise<{ documentId: string }> },
) {
  const { documentId } = await params;
  return proxyAuthenticatedGet(
    request,
    `/api/v1/documents/${encodeURIComponent(documentId)}/proposals`,
    ["status", "page", "pageSize"],
  );
}

export async function POST(
  request: NextRequest,
  { params }: { params: Promise<{ documentId: string }> },
) {
  const { documentId } = await params;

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
  const baseVersionId = record.baseVersionId;
  const title = record.title;
  const content = record.content;
  const expiresAt = record.expiresAt;
  const description = record.description;

  if (
    typeof baseVersionId !== "string" ||
    !baseVersionId.trim() ||
    typeof title !== "string" ||
    !title.trim() ||
    typeof content !== "string" ||
    !content.trim() ||
    typeof expiresAt !== "string" ||
    !expiresAt.trim() ||
    (description !== null &&
      description !== undefined &&
      typeof description !== "string")
  ) {
    return NextResponse.json(
      { title: "Validation", detail: "Заполните все обязательные поля." },
      { status: 400 },
    );
  }

  return proxyAuthenticated(
    request,
    `/api/v1/documents/${encodeURIComponent(documentId)}/proposals`,
    {
      method: "POST",
      body: {
        baseVersionId: baseVersionId.trim(),
        title: title.trim(),
        content,
        expiresAt: expiresAt.trim(),
        description:
          typeof description === "string" && description.trim()
            ? description.trim()
            : null,
      },
    },
  );
}
