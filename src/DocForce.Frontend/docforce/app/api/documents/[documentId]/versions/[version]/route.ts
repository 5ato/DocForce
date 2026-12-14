import type { NextRequest } from "next/server";
import { proxyAuthenticatedGet } from "@/lib/server/authenticated-proxy";

export async function GET(
  request: NextRequest,
  {
    params,
  }: { params: Promise<{ documentId: string; version: string }> },
) {
  const { documentId, version } = await params;
  return proxyAuthenticatedGet(
    request,
    `/api/v1/documents/${encodeURIComponent(documentId)}/versions/${encodeURIComponent(version)}`,
  );
}
