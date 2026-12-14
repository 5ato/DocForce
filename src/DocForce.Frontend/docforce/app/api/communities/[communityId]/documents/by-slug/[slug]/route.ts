import type { NextRequest } from "next/server";
import { proxyAuthenticatedGet } from "@/lib/server/authenticated-proxy";

export async function GET(
  request: NextRequest,
  { params }: { params: Promise<{ communityId: string; slug: string }> },
) {
  const { communityId, slug } = await params;
  return proxyAuthenticatedGet(
    request,
    `/api/v1/communities/${encodeURIComponent(communityId)}/documents/by-slug/${encodeURIComponent(slug.toLowerCase())}`,
  );
}
