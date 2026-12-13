import type { NextRequest } from "next/server";
import { proxyAuthenticatedGet } from "@/lib/server/authenticated-proxy";

export async function GET(request: NextRequest) {
  return proxyAuthenticatedGet(request, "/api/v1/users/me/pending-votes", [
    "communityId",
    "page",
    "pageSize",
  ]);
}
