export type BoardCardField =
  | 'title'
  | 'description'
  | 'priority'
  | 'dueDate'
  | 'assignees'
  | 'tags'
  | 'createdBy'
  | 'createdUtc';

export type BoardCardConfig = {
  projectId: number | null;
  visibleFields: BoardCardField[];
};

export const DEFAULT_BOARD_CARD_FIELDS: BoardCardField[] = [
  'title',
  'priority',
  'dueDate',
  'assignees',
];
