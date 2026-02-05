export type ToolbarFeature =
  | 'bold'
  | 'italic'
  | 'underline'
  | 'heading'
  | 'bulletList'
  | 'orderedList'
  | 'link'
  | 'code'
  | 'blockquote'
  | 'horizontalRule'
  | 'textAlign'
  | 'textColor'
  | 'fontSize'
  | 'textOpacity'
  | 'undo'
  | 'redo';

export type ColorOption = {
  label: string;
  value: string;
};

export type OpacityOption = {
  label: string;
  value: string;
};

export type RichTextToolbarConfig = Partial<Record<ToolbarFeature, boolean>> & {
  headingLevels?: (1 | 2 | 3 | 4 | 5 | 6)[];
  linkOptions?: {
    openOnClick?: boolean;
    autolink?: boolean;
  };
  textAlignOptions?: ('left' | 'center' | 'right' | 'justify')[];
  textColorOptions?: ColorOption[];
  fontSizeOptions?: string[];
  textOpacityOptions?: OpacityOption[];
};
