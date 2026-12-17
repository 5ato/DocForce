import type { NextRequest } from "next/server";
import { proxyAuthenticatedGet } from "@/lib/server/authenticated-proxy";

export async function GET(
  request: NextRequest,
  { params }: { params: Promise<{ token: string }> },
) {
  const { token } = await params;
  return proxyAuthenticatedGet(
    request,
    `/api/v1/invitations/${encodeURIComponent(token)}`,
  );
}
