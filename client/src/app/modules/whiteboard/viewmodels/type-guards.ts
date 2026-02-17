import { WhiteboardElement } from './whiteboard-element';

export function isLineElement(el: WhiteboardElement): boolean {
  return el.type === 'line' || el.type === 'arrow';
}

export function isTextElement(el: WhiteboardElement): boolean {
  return el.type === 'text' || el.type === 'sticky';
}

export function isPenElement(el: WhiteboardElement): boolean {
  return el.type === 'pen';
}

export function isShapeElement(el: WhiteboardElement): boolean {
  return el.type === 'rectangle' || el.type === 'ellipse';
}
