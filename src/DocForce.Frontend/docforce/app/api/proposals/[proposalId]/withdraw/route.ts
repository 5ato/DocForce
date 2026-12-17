import type { NextRequest } from "next/server";
import { proxyAuthenticated } from "@/lib/server/authenticated-proxy";

export async function POST(
  request: NextRequest,
  { params }: { params: Promise<{ proposalId: string }> },
) {
  const { proposalId } = await params;
  return proxyAuthenticated(
    request,
    `/api/v1/proposals/${encodeURIComponent(proposalId)}/withdraw`,
    { method: "POST" },
  );
}
