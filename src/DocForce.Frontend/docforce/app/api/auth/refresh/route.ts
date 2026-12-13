import type { NextRequest } from "next/server";
import { proxyRefresh } from "@/lib/server/auth-proxy";

export async function POST(request: NextRequest) {
  return proxyRefresh(request);
}
