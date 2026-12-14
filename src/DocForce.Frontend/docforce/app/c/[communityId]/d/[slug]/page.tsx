import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { DocumentPage } from "@/components/documents/document-page";

export const metadata: Metadata = {
  title: "Документ",
  description: "Страница базы знаний сообщества в DocForce.",
};

// Доступ зависит от cookie из запроса — роут рендерится на запрос.
export const instant = false;

export default async function DocumentRoute({
  params,
  searchParams,
}: {
  params: Promise<{ communityId: string; slug: string }>;
  searchParams: Promise<{ v?: string | string[] }>;
}) {
  // Имена cookie совпадают с ACCESS_COOKIE / REFRESH_COOKIE в lib/server/backend.ts.
  const cookieStore = await cookies();
  if (
    !cookieStore.get("df_access")?.value &&
    !cookieStore.get("df_refresh")?.value
  ) {
    redirect("/login");
  }

  const { communityId, slug } = await params;
  const query = await searchParams;
  const versionQuery = Array.isArray(query.v) ? query.v[0] : query.v;

  return (
    <DocumentPage
      communityId={communityId}
      slug={decodeURIComponent(slug).toLowerCase()}
      versionQuery={versionQuery}
    />
  );
}
