"use client";

import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import rehypeSanitize from "rehype-sanitize";

/**
 * Рендер Markdown пользователя: GFM включён, сырой HTML санитизируется
 * (rehype-raw намеренно не подключаем). Заголовки понижены на уровень
 * под h1 экрана с сохранением размеров (классы md-h* в globals.css).
 */
export function MarkdownContent({ markdown }: { markdown: string }) {
  return (
    <div className="markdown">
      <ReactMarkdown
        remarkPlugins={[remarkGfm]}
        rehypePlugins={[rehypeSanitize]}
        components={{
          h1: ({ children }) => <h2 className="md-h1">{children}</h2>,
          h2: ({ children }) => <h3 className="md-h2">{children}</h3>,
          h3: ({ children }) => <h4 className="md-h3">{children}</h4>,
          h4: ({ children }) => <h5 className="md-h3">{children}</h5>,
          h5: ({ children }) => <h6 className="md-h3">{children}</h6>,
          a: ({ href, children }) => {
            const isExternal = href?.startsWith("http://") || href?.startsWith("https://");
            return (
              <a
                href={href}
                {...(isExternal
                  ? { target: "_blank", rel: "noreferrer noopener" }
                  : {})}
              >
                {children}
              </a>
            );
          },
          img: ({ src, alt }) => (
            // eslint-disable-next-line @next/next/no-img-element -- пользовательский Markdown
            <img src={src} alt={alt ?? ""} loading="lazy" />
          ),
        }}
      >
        {markdown}
      </ReactMarkdown>
    </div>
  );
}
