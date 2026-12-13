const RU_MAP: Record<string, string> = {
  а: "a",
  б: "b",
  в: "v",
  г: "g",
  д: "d",
  е: "e",
  ё: "yo",
  ж: "zh",
  з: "z",
  и: "i",
  й: "y",
  к: "k",
  л: "l",
  м: "m",
  н: "n",
  о: "o",
  п: "p",
  р: "r",
  с: "s",
  т: "t",
  у: "u",
  ф: "f",
  х: "h",
  ц: "ts",
  ч: "ch",
  ш: "sh",
  щ: "shch",
  ъ: "",
  ы: "y",
  ь: "",
  э: "e",
  ю: "yu",
  я: "ya",
};

/** Транслитерация кириллицы в латиницу, остальное без изменений. */
export function transliterateRu(text: string): string {
  let result = "";
  for (const char of text.toLowerCase()) {
    result += RU_MAP[char] ?? char;
  }
  return result;
}

/**
 * Полная нормализация в slug: транслитерация, нижний регистр,
 * все последовательности не-[a-z0-9] — в один дефис, края обрезаны.
 */
export function slugify(text: string): string {
  return transliterateRu(text)
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");
}

export const SLUG_PATTERN = /^[a-z0-9]+(?:-[a-z0-9]+)*$/;

export const RESERVED_SLUGS = ["new", "members", "invitations", "settings"] as const;

export function isReservedSlug(slug: string): boolean {
  return (RESERVED_SLUGS as readonly string[]).includes(slug);
}
