import { JSONContent } from '@tiptap/core';

export class TiptapUtils {
  /**
   * Extracts plain text from Tiptap JSON content.
   * Handles both JSON objects and JSON strings.
   */
  static getPlainText(content: string | JSONContent | null | undefined): string {
    if (!content) return '';

    if (typeof content === 'string') {
      if (!content.trim().startsWith('{')) {
        return content;
      }
      try {
        const parsed = JSON.parse(content);
        return this.extractTextFromJSON(parsed).trim();
      } catch {
        return content;
      }
    }

    return this.extractTextFromJSON(content).trim();
  }

  private static extractTextFromJSON(node: JSONContent): string {
    if (!node) return '';

    if (node.type === 'text') {
      return (node as { text?: string }).text || '';
    }

    let text = '';

    if (Array.isArray(node.content)) {
      text = node.content.map((child: JSONContent) => this.extractTextFromJSON(child)).join(' ');
    } else if (node.content) {
      text = this.extractTextFromJSON(node.content);
    }

    // Add spacing for block elements to prevent words from sticking together
    if (
      node.type &&
      ['paragraph', 'heading', 'listItem', 'bulletList', 'orderedList'].includes(node.type) &&
      text
    ) {
      return text + ' ';
    }

    return text;
  }
}
