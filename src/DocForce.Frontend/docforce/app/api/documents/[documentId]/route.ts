import type { NextRequest } from "next/server";
import {
  proxyAuthenticated,
  proxyAuthenticatedGet,
} from "@/lib/server/authenticated-proxy";

export async function GET(
  request: NextRequest,
  { params }: { params: Promise<{ documentId: string }> },
) {
  const { documentId } = await params;
  return proxyAuthenticatedGet(
    request,
    `/api/v1/documents/${encodeURIComponent(documentId)}`,
  );
}

export async function DELETE(
  request: NextRequest,
  { params }: { params: Promise<{ documentId: string }> },
) {
  const { documentId } = await params;
  return proxyAuthenticated(
    request,
    `/api/v1/documents/${encodeURIComponent(documentId)}`,
    { method: "DELETE" },
  );
}
