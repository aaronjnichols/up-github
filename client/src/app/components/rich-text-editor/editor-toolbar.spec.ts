import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Icon } from '../icon/icon';
import { EditorToolbar } from './editor-toolbar';
import { ToolbarButton } from './toolbar-button';

describe('EditorToolbar', () => {
  let component: EditorToolbar;
  let fixture: ComponentFixture<EditorToolbar>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EditorToolbar, ToolbarButton, Icon],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(EditorToolbar);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render bold button when configured', async () => {
    fixture.componentRef.setInput('config', { bold: true });
    fixture.detectChanges();

    const boldBtn = fixture.debugElement.query(By.css('button[aria-label="Bold"]'));
    expect(boldBtn).toBeTruthy();
  });

  it('should not render italic button when configured as false', async () => {
    fixture.componentRef.setInput('config', { italic: false });
    fixture.detectChanges();

    const italicBtn = fixture.debugElement.query(By.css('button[aria-label="Italic"]'));
    expect(italicBtn).toBeNull();
  });

  it('should emit linkRequested when link button is clicked', async () => {
    fixture.componentRef.setInput('config', { link: true });
    fixture.detectChanges();

    const spy = vi.spyOn(component.linkRequested, 'emit');
    const linkBtn = fixture.debugElement.query(By.css('button[aria-label="Link"]'));
    expect(linkBtn, 'Link button should exist').toBeTruthy();
    linkBtn.nativeElement.click();
    fixture.detectChanges();

    expect(spy).toHaveBeenCalled();
  });

  it('should render correct number of heading levels', () => {
    fixture.componentRef.setInput('config', {
      heading: true,
      headingLevels: [1, 2],
    });
    fixture.detectChanges();

    const buttons = fixture.debugElement.queryAll(By.css('button[aria-label^="Heading"]'));
    expect(buttons.length).toBe(2);
  });
});
