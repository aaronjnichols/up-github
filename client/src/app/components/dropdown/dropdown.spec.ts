import { Component, provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DropDown } from 'app/components/dropdown/dropdown';
import { ElementIdService } from 'app/services/element-id-service';
import { vi } from 'vitest';

@Component({
  standalone: true,
  imports: [DropDown],
  template: `
    <app-dropdown
      [items]="items()"
      [placeholder]="placeholder()"
      [clearable]="clearable()"
      [multiple]="multiple()" />
  `,
})
class TestHostComponent {
  items = signal<unknown[]>([]);
  placeholder = signal('Select an item');
  clearable = signal(false);
  multiple = signal(false);
}

describe('DropDown', () => {
  let hostComponent: TestHostComponent;
  let fixture: ComponentFixture<TestHostComponent>;
  let dropdownComponent: DropDown<unknown>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestHostComponent, DropDown],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: ElementIdService,
          useValue: { generateId: () => 'test-id' },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TestHostComponent);
    hostComponent = fixture.componentInstance;
    fixture.detectChanges();

    const dropdownDebugElement = fixture.debugElement.children[0];
    dropdownComponent = dropdownDebugElement.componentInstance;
  });

  it('should create', () => {
    expect(dropdownComponent).toBeTruthy();
  });

  it('should display placeholder when no item is selected', () => {
    hostComponent.placeholder.set('Choose an option');
    fixture.detectChanges();
    const input = fixture.nativeElement.querySelector('input[type="text"]') as HTMLInputElement;
    expect(input.placeholder).toBe('Choose an option');
  });

  it('should toggle dropdown and show popover when clicked', () => {
    hostComponent.items.set(['Apple', 'Banana']);
    fixture.detectChanges();

    const trigger = fixture.nativeElement.querySelector('.input') as HTMLElement;
    const popover = fixture.nativeElement.querySelector('#dropdown-list') as HTMLElement;

    // Spy on popover methods
    const showSpy = vi.spyOn(popover, 'showPopover');
    const hideSpy = vi.spyOn(popover, 'hidePopover');

    trigger.click();
    fixture.detectChanges();

    expect(dropdownComponent['open']()).toBe(true);
    expect(showSpy).toHaveBeenCalled();

    trigger.click();
    fixture.detectChanges();

    expect(dropdownComponent['open']()).toBe(false);
    expect(hideSpy).toHaveBeenCalled();
  });

  it('should update popover position when opened', () => {
    hostComponent.items.set(['Apple']);
    fixture.detectChanges();

    const trigger = fixture.nativeElement.querySelector('button');
    const rect = { top: 60, bottom: 100, left: 50, width: 200 };
    vi.spyOn(trigger, 'getBoundingClientRect').mockReturnValue(rect as DOMRect);

    dropdownComponent['openDropdown']();
    fixture.detectChanges();

    expect(dropdownComponent['popoverTop']()).toBe(104);
    expect(dropdownComponent['popoverLeft']()).toBe(50);
    expect(dropdownComponent['popoverWidth']()).toBe(200);
  });

  it('should update position on window resize', () => {
    hostComponent.items.set(['Apple']);
    fixture.detectChanges();

    const trigger = fixture.nativeElement.querySelector('button');
    const initialRect = { top: 60, bottom: 100, left: 50, width: 200 };
    const spy = vi.spyOn(trigger, 'getBoundingClientRect').mockReturnValue(initialRect as DOMRect);

    dropdownComponent['openDropdown']();
    fixture.detectChanges();

    const newRect = { top: 80, bottom: 120, left: 60, width: 210 };
    spy.mockReturnValue(newRect as DOMRect);

    window.dispatchEvent(new Event('resize'));
    fixture.detectChanges();

    expect(dropdownComponent['popoverTop']()).toBe(124);
    expect(dropdownComponent['popoverLeft']()).toBe(60);
    expect(dropdownComponent['popoverWidth']()).toBe(210);
  });

  it('should allow clearing selection when clearable', () => {
    hostComponent.items.set(['Apple', 'Banana']);
    hostComponent.clearable.set(true);
    fixture.detectChanges();

    dropdownComponent['selectItem']('Apple', 0);
    fixture.detectChanges();

    const clearButton = fixture.nativeElement.querySelector(
      'button[aria-label="Clear selection"]',
    ) as HTMLButtonElement;
    expect(clearButton).toBeTruthy();
    expect(dropdownComponent['open']()).toBe(false);

    clearButton.click();
    fixture.detectChanges();

    expect(dropdownComponent['effectiveSelectedItem']()).toBeNull();
    expect(dropdownComponent['open']()).toBe(false);
  });

  it('should allow selecting multiple items when multiple is true', () => {
    hostComponent.items.set(['Apple', 'Banana', 'Cherry']);
    hostComponent.multiple.set(true);
    fixture.detectChanges();

    dropdownComponent['selectItem']('Apple', 0);
    dropdownComponent['selectItem']('Banana', 1);
    dropdownComponent['openDropdown']();
    fixture.detectChanges();

    expect(dropdownComponent['open']()).toBe(true);
    expect(dropdownComponent['effectiveSelectedItems']()).toEqual(['Apple', 'Banana']);
    const checkboxes = fixture.nativeElement.querySelectorAll(
      '#dropdown-list input[type="checkbox"]',
    );
    expect((checkboxes[0] as HTMLInputElement).checked).toBe(true);
    expect((checkboxes[1] as HTMLInputElement).checked).toBe(true);
  });

  it('should emit an empty array when clearing in multiple mode', () => {
    hostComponent.items.set(['Apple', 'Banana']);
    hostComponent.clearable.set(true);
    hostComponent.multiple.set(true);
    fixture.detectChanges();

    const onChangeSpy = vi.fn();
    dropdownComponent.registerOnChange(onChangeSpy);
    dropdownComponent['selectItem']('Apple', 0);
    fixture.detectChanges();

    const clearButton = fixture.nativeElement.querySelector(
      'button[aria-label="Clear selection"]',
    ) as HTMLButtonElement;
    clearButton.click();
    fixture.detectChanges();

    expect(dropdownComponent['effectiveSelectedItems']()).toEqual([]);
    expect(onChangeSpy).toHaveBeenLastCalledWith([]);
  });
});
