import {
  createRichTextDocument,
  getTextElementHtml,
  getTextElementPlainText,
  getTextElementRichText,
  normalizeRichTextDocument,
  normalizeRichTextHtml,
} from './text-content';

describe('text-content', () => {
  it('should build a basic rich text document from plain text', () => {
    const result = createRichTextDocument('Hello\nWorld');

    expect(result).toEqual({
      type: 'doc',
      content: [
        { type: 'paragraph', content: [{ type: 'text', text: 'Hello' }] },
        { type: 'paragraph', content: [{ type: 'text', text: 'World' }] },
      ],
    });
  });

  it('should prefer stored rich text when available', () => {
    const richText = {
      type: 'doc',
      content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Formatted' }] }],
    };

    expect(getTextElementRichText({ text: '', richText })).toEqual(richText);
    expect(getTextElementPlainText({ text: '', richText })).toBe('Formatted');
  });

  it('should render plain text as escaped html paragraphs', () => {
    const html = getTextElementHtml({ text: '<script>alert(1)</script>\nSecond line' });

    expect(html).toContain('&lt;script&gt;alert(1)&lt;/script&gt;');
    expect(html).toContain('<p>Second&nbsp;line</p>');
  });

  it('should trim trailing empty blocks from rich text lists', () => {
    const normalized = normalizeRichTextDocument({
      type: 'doc',
      content: [
        {
          type: 'orderedList',
          content: [
            {
              type: 'listItem',
              content: [{ type: 'paragraph', content: [{ type: 'text', text: 'One' }] }],
            },
            {
              type: 'listItem',
              content: [{ type: 'paragraph', content: [] }],
            },
          ],
        },
        { type: 'paragraph', content: [] },
      ],
    });

    expect(normalized).toEqual({
      type: 'doc',
      content: [
        {
          type: 'orderedList',
          content: [
            {
              type: 'listItem',
              content: [{ type: 'paragraph', content: [{ type: 'text', text: 'One' }] }],
            },
          ],
        },
      ],
    });
  });

  it('should trim empty html blocks around list markup', () => {
    const html = normalizeRichTextHtml(
      '<p><br></p><p><br></p><ul><li><p>Item</p></li></ul><p><br></p>',
    );

    expect(html).toBe('<ul><li><p>Item</p></li></ul>');
  });
});
