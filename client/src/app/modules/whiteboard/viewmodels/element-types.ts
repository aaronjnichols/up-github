import { JSONContent } from '@tiptap/core';

export type ElementType =
  | 'pen'
  | 'rectangle'
  | 'ellipse'
  | 'line'
  | 'arrow'
  | 'text'
  | 'sticky'
  | 'image';

export type LineType = 'straight' | 'curved' | 'orthogonal';
export type ArrowHeadType = 'none' | 'arrow' | 'dot' | 'square' | 'hollow-arrow';
export type LineStyle = 'solid' | 'dashed' | 'dotted';

export type ElementStyle = {
  strokeColor?: string;
  fillColor?: string;
  strokeWidth?: number;
  fontSize?: number;
  fontFamily?: string;
  lineStyle?: LineStyle;
  startArrowHead?: ArrowHeadType;
  endArrowHead?: ArrowHeadType;
  lineType?: LineType;
};

export type AnchorData = {
  elementId: string;
  offsetX: number;
  offsetY: number;
};

export type PenElementData = {
  points: { x: number; y: number }[];
};

export type TextElementData = {
  text: string;
  richText?: JSONContent | null;
  richHtml?: string | null;
};
export type ImageElementData = {
  src: string;
};

export type LineElementData = {
  startAnchor?: AnchorData;
  endAnchor?: AnchorData;
  elbows?: { x: number; y: number }[];
};

export type ShapeElementData = Record<string, never>;

export type ElementData =
  | PenElementData
  | TextElementData
  | ImageElementData
  | LineElementData
  | ShapeElementData;
