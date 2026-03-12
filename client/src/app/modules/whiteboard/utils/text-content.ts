import { JSONContent } from '@tiptap/core';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import { TextElementData } from '../viewmodels/element-types';

export function createRichTextDocument(text: string): JSONContent {
  const lines = text.split('\n');
  const content = lines.map<JSONContent>((line) => ({
    type: 'paragraph',
    content: line ? [{ type: 'text', text: line }] : [],
  }));

  return {
    type: 'doc',
    content: content.length > 0 ? content : [{ type: 'paragraph', content: [] }],
  };
}

export function getTextElementPlainText(data: TextElementData): string {
  if (data.text) {
    return data.text;
  }

  return TiptapUtils.getPlainText(data.richText);
}

export function getTextElementRichText(data: TextElementData): JSONContent {
  return normalizeRichTextDocument(
    data.richText ?? createRichTextDocument(getTextElementPlainText(data)),
  );
}

export function getTextElementHtml(data: TextElementData): string {
  if (data.richHtml) {
    return normalizeRichTextHtml(data.richHtml);
  }

  const text = getTextElementPlainText(data);
  const lines = text.split('\n');

  return normalizeRichTextHtml(
    lines.map((line) => `<p>${escapeHtml(line).replaceAll(' ', '&nbsp;') || '<br>'}</p>`).join(''),
  );
}

export function normalizeRichTextDocument(content: JSONContent): JSONContent {
  if (!content || content.type !== 'doc') {
    return createRichTextDocument('');
  }

  const normalized = normalizeNode(content);
  const normalizedContent = Array.isArray(normalized.content) ? [...normalized.content] : [];

  trimBoundaryEmptyParagraphsAroundLists(normalizedContent);

  return {
    ...normalized,
    type: 'doc',
    content:
      normalizedContent.length > 0 ? normalizedContent : [{ type: 'paragraph', content: [] }],
  };
}

function normalizeNode(node: JSONContent): JSONContent {
  const normalizedChildren = Array.isArray(node.content)
    ? node.content.map((child) => normalizeNode(child))
    : undefined;

  if (node.type === 'bulletList' || node.type === 'orderedList') {
    const listItems = Array.isArray(normalizedChildren)
      ? normalizedChildren.filter((child) => child.type === 'listItem')
      : [];

    while (listItems.length > 1 && isEmptyListItem(listItems[listItems.length - 1])) {
      listItems.pop();
    }

    return {
      ...node,
      content: listItems,
    };
  }

  if (node.type === 'listItem') {
    const listItemContent = Array.isArray(normalizedChildren) ? [...normalizedChildren] : [];
    trimBoundaryEmptyParagraphs(listItemContent);

    return {
      ...node,
      content: listItemContent.length > 0 ? listItemContent : [{ type: 'paragraph', content: [] }],
    };
  }

  if (Array.isArray(normalizedChildren)) {
    return {
      ...node,
      content: normalizedChildren,
    };
  }

  return { ...node };
}

export function normalizeRichTextHtml(html: string): string {
  if (!html || typeof DOMParser === 'undefined') {
    return html;
  }

  const documentFragment = new DOMParser().parseFromString(`<body>${html}</body>`, 'text/html');
  const body = documentFragment.body;

  trimBoundaryEmptyElements(body, 'p');

  body.querySelectorAll('ul, ol').forEach((list) => {
    trimBoundaryEmptyListItems(list);
  });

  return body.innerHTML || '<p><br></p>';
}

function trimBoundaryEmptyParagraphs(nodes: JSONContent[]): void {
  while (nodes.length > 0 && isEmptyParagraph(nodes[0])) {
    nodes.shift();
  }

  while (nodes.length > 0 && isEmptyParagraph(nodes[nodes.length - 1])) {
    nodes.pop();
  }
}

function trimBoundaryEmptyParagraphsAroundLists(nodes: JSONContent[]): void {
  const hasList = nodes.some((node) => node.type === 'bulletList' || node.type === 'orderedList');
  if (!hasList) {
    return;
  }

  trimBoundaryEmptyParagraphs(nodes);
}

function isEmptyListItem(node: JSONContent | undefined): boolean {
  if (!node || node.type !== 'listItem') {
    return false;
  }

  if (!Array.isArray(node.content) || node.content.length === 0) {
    return true;
  }

  return node.content.every((child) => isEmptyParagraph(child));
}

function isEmptyParagraph(node: JSONContent | undefined): boolean {
  if (!node || node.type !== 'paragraph') {
    return false;
  }

  return !hasMeaningfulContent(node);
}

function hasMeaningfulContent(node: JSONContent | undefined): boolean {
  if (!node) {
    return false;
  }

  if (node.type === 'text') {
    return Boolean(node.text && node.text.trim().length > 0);
  }

  if (!Array.isArray(node.content) || node.content.length === 0) {
    return false;
  }

  return node.content.some((child) => hasMeaningfulContent(child));
}

function trimBoundaryEmptyElements(parent: HTMLElement, selector: string): void {
  while (parent.firstElementChild?.matches(selector) && isEmptyElement(parent.firstElementChild)) {
    parent.firstElementChild.remove();
  }

  while (parent.lastElementChild?.matches(selector) && isEmptyElement(parent.lastElementChild)) {
    parent.lastElementChild.remove();
  }
}

function trimBoundaryEmptyListItems(list: Element): void {
  while (list.firstElementChild?.matches('li') && isEmptyElement(list.firstElementChild)) {
    list.firstElementChild.remove();
  }

  while (list.lastElementChild?.matches('li') && isEmptyElement(list.lastElementChild)) {
    list.lastElementChild.remove();
  }
}

function isEmptyElement(element: Element): boolean {
  const text = element.textContent?.replaceAll('\u00a0', ' ').trim() ?? '';
  return text.length === 0 && !element.querySelector('img');
}

function escapeHtml(value: string): string {
  return value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;');
}
