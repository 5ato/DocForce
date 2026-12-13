import type { NextRequest } from "next/server";
import { proxyAuthenticatedGet } from "@/lib/server/authenticated-proxy";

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
