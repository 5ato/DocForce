import type { NextRequest } from "next/server";
import { proxyRevoke } from "@/lib/server/auth-proxy";

export async function POST(request: NextRequest) {
  return proxyRevoke(request);
}
