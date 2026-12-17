import type { NextRequest } from "next/server";
import { proxyAuthenticated } from "@/lib/server/authenticated-proxy";

export async function DELETE(
  request: NextRequest,
  { params }: { params: Promise<{ communityId: string }> },
) {
  const { communityId } = await params;
  return proxyAuthenticated(
    request,
    `/api/v1/communities/${encodeURIComponent(communityId)}/members/me`,
    { method: "DELETE" },
  );
}
