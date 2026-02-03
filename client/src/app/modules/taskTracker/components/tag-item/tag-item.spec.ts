import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { Tag } from '../../viewmodels/task';
import { TagItem } from './tag-item';

describe('TagItem', () => {
  let component: TagItem;
  let fixture: ComponentFixture<TagItem>;
  const mockTag: Tag = {
    id: 1,
    name: 'test tag',
    color: '#ff0000',
    projectId: 1,
    createdUtc: Date.now(),
    createdBy: 'Test User',
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TagItem],
    }).compileComponents();

    fixture = TestBed.createComponent(TagItem);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('tag', mockTag);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display the tag name', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('span')?.textContent).toContain(mockTag.name);
  });

  it('should emit edit when clicked', () => {
    const spy = vi.spyOn(component.edit, 'emit');
    const tagElement = fixture.nativeElement.querySelector('[role="button"]');
    tagElement.click();
    expect(spy).toHaveBeenCalledWith(mockTag);
  });

  it('should emit delete when delete button is clicked', () => {
    const spy = vi.spyOn(component.delete, 'emit');
    const deleteButton = fixture.nativeElement.querySelector('[title="Delete Tag"]');
    deleteButton.click();
    expect(spy).toHaveBeenCalled();
    const callArgs = spy.mock.calls[0][0];
    expect(callArgs.tag).toBe(mockTag);
  });
});
