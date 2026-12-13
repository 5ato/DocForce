import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { CreateDocumentForm } from "@/components/documents/create-document-form";

export const metadata: Metadata = {
  title: "Новый документ",
  description: "Создайте новую страницу в сообществе DocForce.",
};

// Доступ зависит от cookie из запроса — роут рендерится на запрос.
export const instant = false;

export default async function NewDocumentPage({
  params,
}: {
  params: Promise<{ communityId: string }>;
}) {
  // Имена cookie совпадают с ACCESS_COOKIE / REFRESH_COOKIE в lib/server/backend.ts.
  const cookieStore = await cookies();
  if (
    !cookieStore.get("df_access")?.value &&
    !cookieStore.get("df_refresh")?.value
  ) {
    redirect("/login");
  }

  const { communityId } = await params;

  return <CreateDocumentForm communityId={communityId} />;
}
