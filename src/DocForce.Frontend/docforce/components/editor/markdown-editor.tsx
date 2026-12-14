"use client";

import { useEffect, useRef } from "react";
import { EditorContent, useEditor, useEditorState } from "@tiptap/react";
import StarterKit from "@tiptap/starter-kit";
import { Markdown } from "@tiptap/markdown";
import Placeholder from "@tiptap/extension-placeholder";
import {
  Bold,
  Braces,
  Code,
  Heading1,
  Heading2,
  Heading3,
  Italic,
  List,
  ListOrdered,
  Quote,
  Redo2,
  Strikethrough,
  Underline,
  Undo2,
  type LucideIcon,
} from "lucide-react";

export type MarkdownEditorProps = {
  initialMarkdown?: string;
  /** Базовый текст для dirty-проверки («нет изменений» сравнивается после сериализации). */
  baselineMarkdown?: string;
  onChange: (markdown: string, meta: { dirty: boolean }) => void;
  onBlur?: () => void;
  inputId?: string;
  describedBy?: string;
  invalid?: boolean;
  disabled?: boolean;
  placeholder?: string;
};

type ToolbarButtonDef = {
  label: string;
  icon: LucideIcon;
  activeKey: string | null;
  run: () => void;
  disabled?: boolean;
};

export function MarkdownEditor({
  initialMarkdown,
  baselineMarkdown,
  onChange,
  onBlur,
  inputId,
  describedBy,
  invalid = false,
  disabled = false,
  placeholder = "Напишите текст страницы…",
}: MarkdownEditorProps) {
  const onChangeRef = useRef(onChange);
  const onBlurRef = useRef(onBlur);
  const lastEmittedRef = useRef<string | undefined>(undefined);
  const baselineRef = useRef<string>("");

  useEffect(() => {
    onChangeRef.current = onChange;
    onBlurRef.current = onBlur;
  });

  const editor = useEditor({
    extensions: [
      StarterKit.configure({
        heading: { levels: [1, 2, 3] },
        link: { openOnClick: false },
      }),
      Markdown.configure({
        markedOptions: { gfm: true, breaks: false },
      }),
      Placeholder.configure({
        placeholder,
        emptyEditorClass: "tiptap-empty",
      }),
    ],
    content: initialMarkdown ?? "",
    contentType: "markdown",
    // Next.js: редактор создаём только в браузере после гидратации.
    immediatelyRender: false,
    editable: !disabled,
    editorProps: {
      attributes: {
        ...(inputId ? { id: inputId } : {}),
        class: "markdown-editor-content",
        "aria-label": "Текст страницы",
        ...(describedBy ? { "aria-describedby": describedBy } : {}),
        ...(invalid ? { "aria-invalid": "true" } : {}),
      },
    },
    onUpdate: ({ editor: current }) => {
      const markdown = current.getMarkdown();
      lastEmittedRef.current = markdown;
      onChangeRef.current(markdown, { dirty: markdown !== baselineRef.current });
    },
    onBlur: () => {
      onBlurRef.current?.();
    },
  });

  const active = useEditorState({
    editor,
    selector: ({ editor: current }) => {
      if (!current) return null;
      return {
        bold: current.isActive("bold"),
        italic: current.isActive("italic"),
        underline: current.isActive("underline"),
        strike: current.isActive("strike"),
        code: current.isActive("code"),
        heading1: current.isActive("heading", { level: 1 }),
        heading2: current.isActive("heading", { level: 2 }),
        heading3: current.isActive("heading", { level: 3 }),
        bulletList: current.isActive("bulletList"),
        orderedList: current.isActive("orderedList"),
        blockquote: current.isActive("blockquote"),
        codeBlock: current.isActive("codeBlock"),
        canUndo: current.can().undo(),
        canRedo: current.can().redo(),
      };
    },
  });

  // Базовый текст для dirty: сериализуем тем же менеджером, что и текущий
  // документ, иначе round-trip нормализация даст ложные «изменения».
  useEffect(() => {
    if (!editor) return;
    const source = baselineMarkdown ?? editor.getMarkdown();
    try {
      const manager = editor.markdown;
      baselineRef.current = manager
        ? manager.serialize(manager.parse(source))
        : source;
    } catch {
      baselineRef.current = source;
    }
  }, [editor, baselineMarkdown]);

  // Внешняя загрузка Markdown (например, существующий текст при редактировании).
  // Собственные изменения не перезаписываем, иначе курсор будет прыгать.
  useEffect(() => {
    if (!editor || initialMarkdown === undefined) return;
    const current = editor.getMarkdown();
    if (initialMarkdown === lastEmittedRef.current) return;
    if (initialMarkdown === current) return;
    editor.commands.setContent(initialMarkdown, { contentType: "markdown" });
    lastEmittedRef.current = editor.getMarkdown();
  }, [editor, initialMarkdown]);

  useEffect(() => {
    editor?.setEditable(!disabled);
  }, [editor, disabled]);

  const chain = () => editor?.chain().focus();

  const buttons: ToolbarButtonDef[] = [
    { label: "Жирный", icon: Bold, activeKey: "bold", run: () => chain()?.toggleBold().run() },
    { label: "Курсив", icon: Italic, activeKey: "italic", run: () => chain()?.toggleItalic().run() },
    { label: "Подчёркнутый", icon: Underline, activeKey: "underline", run: () => chain()?.toggleUnderline().run() },
    { label: "Зачёркнутый", icon: Strikethrough, activeKey: "strike", run: () => chain()?.toggleStrike().run() },
    { label: "Инлайн-код", icon: Code, activeKey: "code", run: () => chain()?.toggleCode().run() },
    { label: "Заголовок 1", icon: Heading1, activeKey: "heading1", run: () => chain()?.toggleHeading({ level: 1 }).run() },
    { label: "Заголовок 2", icon: Heading2, activeKey: "heading2", run: () => chain()?.toggleHeading({ level: 2 }).run() },
    { label: "Заголовок 3", icon: Heading3, activeKey: "heading3", run: () => chain()?.toggleHeading({ level: 3 }).run() },
    { label: "Маркированный список", icon: List, activeKey: "bulletList", run: () => chain()?.toggleBulletList().run() },
    { label: "Нумерованный список", icon: ListOrdered, activeKey: "orderedList", run: () => chain()?.toggleOrderedList().run() },
    { label: "Цитата", icon: Quote, activeKey: "blockquote", run: () => chain()?.toggleBlockquote().run() },
    { label: "Блок кода", icon: Braces, activeKey: "codeBlock", run: () => chain()?.toggleCodeBlock().run() },
    {
      label: "Отменить",
      icon: Undo2,
      activeKey: null,
      disabled: !active?.canUndo,
      run: () => chain()?.undo().run(),
    },
    {
      label: "Повторить",
      icon: Redo2,
      activeKey: null,
      disabled: !active?.canRedo,
      run: () => chain()?.redo().run(),
    },
  ];

  return (
    <div
      className={[
        "tiptap-editor",
        invalid ? "tiptap-editor-invalid" : "",
        disabled ? "tiptap-editor-disabled" : "",
      ]
        .filter(Boolean)
        .join(" ")}
    >
      <div className="tiptap-toolbar" role="toolbar" aria-label="Форматирование текста">
        {buttons.map((button) => {
          const Icon = button.icon;
          const isActive =
            button.activeKey !== null &&
            active !== null &&
            Boolean(
              (active as unknown as Record<string, unknown>)[button.activeKey],
            );
          return (
            <button
              key={button.label}
              type="button"
              className="btn btn-ghost btn-icon"
              style={isActive ? { background: "var(--sunken)" } : undefined}
              aria-label={button.label}
              title={button.label}
              aria-pressed={button.activeKey !== null ? isActive : undefined}
              disabled={!editor || disabled || button.disabled}
              onMouseDown={(event) => event.preventDefault()}
              onClick={button.run}
            >
              <Icon size={16} aria-hidden />
            </button>
          );
        })}
      </div>
      {editor ? (
        <EditorContent editor={editor} />
      ) : (
        <div className="markdown-editor-content" aria-hidden>
          <div className="skeleton w-2/3" />
        </div>
      )}
    </div>
  );
}
