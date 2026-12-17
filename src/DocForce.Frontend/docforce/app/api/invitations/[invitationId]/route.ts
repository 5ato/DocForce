import type { NextRequest } from "next/server";
import { proxyAuthenticatedGet } from "@/lib/server/authenticated-proxy";

export async function GET(
  request: NextRequest,
  { params }: { params: Promise<{ invitationId: string }> },
) {
  const { invitationId } = await params;
  return proxyAuthenticatedGet(
    request,
    `/api/v1/invitations/${encodeURIComponent(invitationId)}`,
  );
}
