import { Component, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Button } from 'app/components/button/button';
import { Modal } from 'app/components/modal/modal';
import { DashboardViewModel, DateOptionViewModel } from '../../../dataDashboards/viewmodels';
import { DashboardFormComponent } from './dashboard-form';

@Component({
  template: `
    <app-dashboard-form
      [isOpen]="isOpen"
      [isEditing]="isEditing"
      [dashboard]="dashboard"
      [dateOptions]="dateOptions" />
  `,
  imports: [DashboardFormComponent],
})
class HostComponent {
  isOpen = true;
  isEditing = true;
  dashboard: DashboardViewModel = {
    id: 1,
    applicationCode: 'ESG',
    name: 'Environmental',
    description: 'Dashboard description',
    isPublic: true,
    displayOrder: 1,
    columnCount: 4,
    showDateRangePicker: true,
    createdUtc: 0,
    createdBy: 'tester',
    modifiedUtc: 0,
    modifiedBy: 'tester',
  };
  dateOptions: DateOptionViewModel[] = [];
}

describe('DashboardFormComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  let hostElement: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(HostComponent);
    hostElement = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
  });

  it('shows the delete button only on the general tab', () => {
    expect(getDeleteButton()).not.toBeNull();

    clickTab('Date Options');
    fixture.detectChanges();

    expect(getDeleteButton()).toBeNull();

    clickTab('General');
    fixture.detectChanges();

    expect(getDeleteButton()).not.toBeNull();
  });

  it('uses an internal scroll container on the date options tab', () => {
    expect(getModalComponent().overflowVisible()).toBe(false);

    clickTab('Date Options');
    fixture.detectChanges();

    expect(getModalComponent().overflowVisible()).toBe(true);

    const scrollContainer = hostElement.querySelector('#dashboard-date-options-scroll-container');
    expect(scrollContainer).not.toBeNull();
    expect(scrollContainer?.className).toContain('overflow-y-auto');
  });

  function clickTab(label: string): void {
    const tab = Array.from(hostElement.querySelectorAll('[role="tab"]')).find((element) => {
      return element.textContent?.trim() === label;
    });
    expect(tab).toBeTruthy();
    (tab as HTMLButtonElement).click();
  }

  function getDeleteButton(): HTMLButtonElement | null {
    const deleteButton = fixture.debugElement
      .queryAll(By.directive(Button))
      .find((element) => element.componentInstance.text() === 'Delete');

    return deleteButton?.nativeElement.querySelector('button') ?? null;
  }

  function getModalComponent(): Modal {
    return fixture.debugElement.query(By.directive(Modal)).componentInstance;
  }
});
