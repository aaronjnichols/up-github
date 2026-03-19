import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Banner } from './banner';

describe('Banner', () => {
  let component: Banner;
  let fixture: ComponentFixture<Banner>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Banner],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(Banner);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render the title and message', () => {
    fixture.componentRef.setInput('title', 'Project saved');
    fixture.componentRef.setInput('message', 'The latest changes are available.');
    fixture.detectChanges();

    const alertElement: HTMLElement = fixture.nativeElement.querySelector('.alert');

    expect(alertElement.textContent).toContain('Project saved');
    expect(alertElement.textContent).toContain('The latest changes are available.');
  });

  it('should hide the message when not provided', () => {
    fixture.componentRef.setInput('title', 'Only title');
    fixture.componentRef.setInput('message', undefined);
    fixture.detectChanges();

    const contentBlocks = fixture.nativeElement.querySelectorAll('.flex-1 > div');
    expect(contentBlocks).toHaveLength(1);
  });

  it('should emit when dismiss is clicked', () => {
    const callback = vi.fn();
    component.dismissed.subscribe(callback);

    const button: HTMLButtonElement = fixture.nativeElement.querySelector('[data-testid="dismiss"]');
    button.click();

    expect(callback).toHaveBeenCalledTimes(1);
  });

  it('should render the icon when provided', () => {
    fixture.componentRef.setInput('icon', 'warning');
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('app-icon')).toBeTruthy();
  });
});
