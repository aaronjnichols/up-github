import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Tag } from '../../viewmodels/task';
import { TagItem } from '../tag-item/tag-item';
import { TagPicker } from './tag-picker';

describe('TagPicker', () => {
  let fixture: ComponentFixture<TagPicker>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TagPicker],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TagPicker);
  });

  it('should not render selected tag items when no tags are selected', () => {
    fixture.detectChanges();

    expect(fixture.debugElement.queryAll(By.directive(TagItem))).toHaveLength(0);
  });

  it('should render selected tag items when tags are selected', () => {
    fixture.componentRef.setInput('tags', [
      {
        id: 1,
        name: 'urgent',
        color: '#ff0000',
      } as Tag,
    ]);
    fixture.detectChanges();

    expect(fixture.debugElement.queryAll(By.directive(TagItem))).toHaveLength(1);
  });
});
