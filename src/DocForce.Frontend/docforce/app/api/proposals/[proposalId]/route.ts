import type { NextRequest } from "next/server";
import { proxyAuthenticatedGet } from "@/lib/server/authenticated-proxy";

export async function GET(
  request: NextRequest,
  { params }: { params: Promise<{ proposalId: string }> },
) {
  const { proposalId } = await params;
  return proxyAuthenticatedGet(
    request,
    `/api/v1/proposals/${encodeURIComponent(proposalId)}`,
  );
}
