import { provideZonelessChangeDetection, ɵSIGNAL as SIGNAL } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { DropDown } from 'app/components/dropdown/dropdown';
import { DateOptionViewModel } from '../../../dataDashboards/viewmodels';
import { DateOptionDropdownComponent } from './date-option-dropdown';

describe('DateOptionDropdownComponent', () => {
  let fixture: ComponentFixture<DateOptionDropdownComponent>;
  let component: DateOptionDropdownComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DateOptionDropdownComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(DateOptionDropdownComponent);
    component = fixture.componentInstance;
  });

  it('should forward the default control size to the shared dropdown', () => {
    setInputSignal(component.options, [createQuarterOption()]);
    fixture.detectChanges();

    expect(component.controlSize()).toBe(48);
  });

  it('should expose a configurable control size input for the shared dropdown binding', () => {
    setInputSignal(component.controlSize, 40);
    setInputSignal(component.options, [createQuarterOption()]);
    fixture.detectChanges();

    const dropdown = fixture.debugElement.query(By.directive(DropDown))
      .componentInstance as DropDown;

    expect(component.controlSize()).toBe(40);
    expect(dropdown.controlSize()).toBe(40);
  });

  function setInputSignal<T>(inputSignal: () => T, value: T): void {
    const node = (
      inputSignal as unknown as {
        [SIGNAL]: { applyValueToInputSignal: (node: unknown, value: T) => void };
      }
    )[SIGNAL];
    node.applyValueToInputSignal(node, value);
  }
});

function createQuarterOption(overrides: Partial<DateOptionViewModel> = {}): DateOptionViewModel {
  return {
    id: 1,
    dashboardId: 1,
    sectionId: 10,
    label: '2026 - Q1',
    dateRangeType: 'Quarterly',
    relativeCode: null,
    year: 2026,
    month: null,
    quarter: 1,
    customStartDate: '2026-01-01',
    customEndDate: '2026-03-31',
    displayOrder: 0,
    isDefault: true,
    createdUtc: 0,
    createdBy: '',
    modifiedUtc: 0,
    modifiedBy: '',
    ...overrides,
  };
}
