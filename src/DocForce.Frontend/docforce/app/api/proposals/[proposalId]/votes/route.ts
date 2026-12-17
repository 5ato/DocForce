import { NextResponse, type NextRequest } from "next/server";
import { proxyAuthenticated } from "@/lib/server/authenticated-proxy";

export async function POST(
  request: NextRequest,
  { params }: { params: Promise<{ proposalId: string }> },
) {
  const { proposalId } = await params;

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
  const decision = record.decision;
  const comment = record.comment;

  const decisionNumber =
    typeof decision === "number"
      ? decision
      : typeof decision === "string"
        ? Number(decision)
        : NaN;

  // VoteDecision: 1 — Approve, 2 — Reject (Pending голосом не отправляется).
  if (
    (decisionNumber !== 1 && decisionNumber !== 2) ||
    (comment !== null &&
      comment !== undefined &&
      typeof comment !== "string")
  ) {
    return NextResponse.json(
      { title: "Validation", detail: "Некорректное решение голосования." },
      { status: 400 },
    );
  }

  return proxyAuthenticated(
    request,
    `/api/v1/proposals/${encodeURIComponent(proposalId)}/votes`,
    {
      method: "POST",
      body: {
        decision: decisionNumber,
        comment:
          typeof comment === "string" && comment.trim()
            ? comment.trim()
            : null,
      },
    },
  );
}
