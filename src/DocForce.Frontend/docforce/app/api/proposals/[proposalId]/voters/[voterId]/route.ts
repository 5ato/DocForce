import type { NextRequest } from "next/server";
import { proxyAuthenticated } from "@/lib/server/authenticated-proxy";

export async function DELETE(
  request: NextRequest,
  { params }: { params: Promise<{ proposalId: string; voterId: string }> },
) {
  const { proposalId, voterId } = await params;
  return proxyAuthenticated(
    request,
    `/api/v1/proposals/${encodeURIComponent(proposalId)}/voters/${encodeURIComponent(voterId)}`,
    { method: "DELETE" },
  );
}
