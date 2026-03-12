import { hasTextEditChanges, normalizeEditedTextFrame } from './board-canvas';

describe('normalizeEditedTextFrame', () => {
  it('should keep the existing origin when the previous frame was already normalized', () => {
    expect(
      normalizeEditedTextFrame(
        {
          x: 120,
          y: 80,
          width: 200,
          height: 100,
        },
        180,
        72,
      ),
    ).toEqual({
      x: 120,
      y: 80,
      width: 180,
      height: 72,
    });
  });

  it('should move the origin left and up when the previous frame used negative dimensions', () => {
    expect(
      normalizeEditedTextFrame(
        {
          x: 300,
          y: 240,
          width: -180,
          height: -90,
        },
        210,
        120,
      ),
    ).toEqual({
      x: 120,
      y: 150,
      width: 210,
      height: 120,
    });
  });

  it('should normalize only the axis that was previously negative', () => {
    expect(
      normalizeEditedTextFrame(
        {
          x: 260,
          y: 140,
          width: -80,
          height: 160,
        },
        140,
        160,
      ),
    ).toEqual({
      x: 180,
      y: 140,
      width: 140,
      height: 160,
    });
  });
});

describe('hasTextEditChanges', () => {
  it('should treat legacy text-only content as unchanged when save returns equivalent normalized html', () => {
    expect(
      hasTextEditChanges(
        {
          width: 180,
          height: 72,
          data: {
            text: 'Legacy note',
          },
        },
        {
          newText: 'Legacy note',
          newWidth: 180,
          newHeight: 72,
          richText: {
            type: 'doc',
            content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Legacy note' }] }],
          },
        },
      ),
    ).toBe(false);
  });

  it('should report a change when the html content differs from the effective previous content', () => {
    expect(
      hasTextEditChanges(
        {
          width: 180,
          height: 72,
          data: {
            text: 'Legacy note',
          },
        },
        {
          newText: 'Legacy note',
          newWidth: 180,
          newHeight: 72,
          richText: {
            type: 'doc',
            content: [
              { type: 'paragraph', content: [{ type: 'text', text: 'Legacy note' }] },
              { type: 'paragraph', content: [{ type: 'text', text: 'More' }] },
            ],
          },
        },
      ),
    ).toBe(true);
  });
});
