import { Component, provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { TaskTrackerTabOption, TaskTrackerTabs } from './task-tracker-tabs';

@Component({
  imports: [TaskTrackerTabs],
  template: `
    <app-task-tracker-tabs
      [tabs]="tabs"
      [activeTab]="activeTab()"
      (activeTabChange)="activeTab.set($event)" />
  `,
})
class TestHostComponent {
  readonly activeTab = signal('details');
  readonly tabs: readonly TaskTrackerTabOption[] = [
    { value: 'details', label: 'Details' },
    { value: 'danger', label: 'Danger Zone', tone: 'danger' },
  ];
}

describe('TaskTrackerTabs', () => {
  let fixture: ComponentFixture<TestHostComponent>;
  let component: TestHostComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestHostComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TestHostComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should mark the active tab', () => {
    const activeButton = fixture.nativeElement.querySelector('.tab-active') as HTMLButtonElement;

    expect(activeButton.textContent?.trim()).toBe('Details');
  });

  it('should update the active tab when a tab is clicked', () => {
    const buttons = fixture.nativeElement.querySelectorAll(
      'button',
    ) as NodeListOf<HTMLButtonElement>;

    buttons[1].click();
    fixture.detectChanges();

    expect(component.activeTab()).toBe('danger');
  });

  it('should apply the danger styling to danger tabs', () => {
    const buttons = fixture.nativeElement.querySelectorAll(
      'button',
    ) as NodeListOf<HTMLButtonElement>;

    expect(buttons[1].className).toContain('text-error');
  });
});
