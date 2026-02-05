import { Extension } from '@tiptap/core';
import '@tiptap/extension-text-style';

export type OpacityOptions = {
  types: string[];
};

declare module '@tiptap/core' {
  // eslint-disable-next-line @typescript-eslint/consistent-type-definitions
  interface Commands<ReturnType> {
    opacity: {
      setOpacity: (opacity: string) => ReturnType;
      unsetOpacity: () => ReturnType;
    };
  }
}

export const Opacity = Extension.create<OpacityOptions>({
  name: 'opacity',

  addOptions() {
    return {
      types: ['textStyle'],
    };
  },

  addGlobalAttributes() {
    return [
      {
        types: this.options.types,
        attributes: {
          opacity: {
            default: null,
            parseHTML: (element) => element.style.opacity || null,
            renderHTML: (attributes) => {
              if (!attributes['opacity']) {
                return {};
              }
              return {
                style: `opacity: ${attributes['opacity']}`,
              };
            },
          },
        },
      },
    ];
  },

  addCommands() {
    return {
      setOpacity:
        (opacity: string) =>
        ({ chain }) => {
          return chain().setMark('textStyle', { opacity }).run();
        },
      unsetOpacity:
        () =>
        ({ chain }) => {
          return chain().setMark('textStyle', { opacity: null }).removeEmptyTextStyle().run();
        },
    };
  },
});
