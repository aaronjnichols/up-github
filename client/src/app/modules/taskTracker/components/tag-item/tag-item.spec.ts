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

  it('should emit clicked when clicked', () => {
    const spy = vi.spyOn(component.clicked, 'emit');
    const tagElement = fixture.nativeElement.querySelector('[role="button"]');
    tagElement.click();
    expect(spy).toHaveBeenCalledWith(mockTag);
  });

  it('should emit remove when remove button is clicked', () => {
    fixture.componentRef.setInput('removable', true);
    fixture.detectChanges();
    const spy = vi.spyOn(component.remove, 'emit');
    const removeButton = fixture.nativeElement.querySelector('[title="Remove Tag"]');
    removeButton.click();
    expect(spy).toHaveBeenCalled();
    const callArgs = spy.mock.calls[0][0] as { tag: Tag; event: Event };
    expect(callArgs.tag).toBe(mockTag);
  });
});
