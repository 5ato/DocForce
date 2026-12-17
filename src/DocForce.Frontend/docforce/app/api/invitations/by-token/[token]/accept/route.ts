import type { NextRequest } from "next/server";
import { proxyAuthenticated } from "@/lib/server/authenticated-proxy";

export async function POST(
  request: NextRequest,
  { params }: { params: Promise<{ token: string }> },
) {
  const { token } = await params;
  return proxyAuthenticated(
    request,
    `/api/v1/invitations/${encodeURIComponent(token)}/accept`,
    { method: "POST" },
  );
}
