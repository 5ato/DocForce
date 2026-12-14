import { NextResponse, type NextRequest } from "next/server";
import { proxyAuthenticated } from "@/lib/server/authenticated-proxy";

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
  const targetVersionId = record.targetVersionId;
  const expiresAt = record.expiresAt;
  const description = record.description;

  if (
    typeof targetVersionId !== "string" ||
    !targetVersionId.trim() ||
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
    `/api/v1/documents/${encodeURIComponent(documentId)}/rollback`,
    {
      method: "POST",
      body: {
        targetVersionId: targetVersionId.trim(),
        expiresAt: expiresAt.trim(),
        description:
          typeof description === "string" && description.trim()
            ? description.trim()
            : null,
      },
    },
  );
}
