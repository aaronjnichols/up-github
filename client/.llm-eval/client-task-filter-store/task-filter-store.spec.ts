import { TaskFilterStore } from './task-filter-store';

describe('TaskFilterStore', () => {
  let store: TaskFilterStore;

  beforeEach(() => {
    store = new TaskFilterStore();
    store.setTasks([
      { id: 1, title: 'Review PTO request', status: 'Pending', priority: 2 },
      { id: 2, title: 'Complete observatory sync', status: 'Completed', priority: 3 },
      { id: 3, title: 'review title research packet', status: 'InProgress', priority: 1 },
    ]);
  });

  it('hides completed tasks by default', () => {
    expect(store.visibleTasks().map((task) => task.id)).toEqual([1, 3]);
  });

  it('filters using a case-insensitive trimmed query', () => {
    store.setQuery('  REVIEW ');

    expect(store.visibleTasks().map((task) => task.id)).toEqual([1, 3]);
  });

  it('sorts by priority descending when requested', () => {
    store.setSortDirection('desc');

    expect(store.visibleTasks().map((task) => task.id)).toEqual([3, 1]);
  });
});
