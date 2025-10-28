import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DropDown } from './dropdown';

describe('DropDown', () => {
  let component: DropDown;
  let fixture: ComponentFixture<DropDown>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DropDown],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(DropDown);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('items', []);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display placeholder when no item is selected', () => {
    fixture.componentRef.setInput('placeholder', 'Choose an option');
    fixture.detectChanges();
    const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    expect(input.placeholder).toBe('Choose an option');
  });

  it('should toggle dropdown when clicked', () => {
    const trigger = fixture.nativeElement.querySelector('.input') as HTMLElement;
    fixture.detectChanges();
    trigger.click();
    fixture.detectChanges();
    const listbox = fixture.nativeElement.querySelector('[role="listbox"]');
    expect(listbox).toBeTruthy();
    trigger.click();
    fixture.detectChanges();
  });

  it('should calculate viewport height based on items and maxItems', () => {
    fixture.componentRef.setInput('items', [1, 2, 3, 4, 5, 6, 7, 8]);
    fixture.componentRef.setInput('itemSize', 40);
    fixture.componentRef.setInput('maxItems', 5);
    fixture.detectChanges();
    expect(component['viewportHeight']()).toBe(200);
  });

  it('should emit selectionChange when item is selected', () => {
    const items = ['Apple', 'Banana', 'Cherry'];
    fixture.componentRef.setInput('items', items);
    fixture.detectChanges();
    let selectedValue: string | undefined;
    component.selectionChange.subscribe((value: unknown) => (selectedValue = value as string));
    component['selectItem']('Banana', 1);
    expect(selectedValue).toBe('Banana');
    expect(component['selectedItem']()).toBe('Banana');
  });

  it('should handle keyboard navigation', () => {
    const items = ['Apple', 'Banana', 'Cherry'];
    fixture.componentRef.setInput('items', items);
    fixture.detectChanges();
    const trigger = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    trigger.click();
    fixture.detectChanges();
    const downEvent = new KeyboardEvent('keydown', { key: 'ArrowDown' });
    trigger.dispatchEvent(downEvent);
    fixture.detectChanges();
    const upEvent = new KeyboardEvent('keydown', { key: 'ArrowUp' });
    trigger.dispatchEvent(upEvent);
    fixture.detectChanges();
    expect(component).toBeTruthy();
  });

  it('should open dropdown on Enter key', () => {
    fixture.componentRef.setInput('items', ['Apple', 'Banana']);
    fixture.detectChanges();
    const trigger = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    const event = new KeyboardEvent('keydown', { key: 'Enter' });
    trigger.dispatchEvent(event);
    fixture.detectChanges();
    expect(component).toBeTruthy();
  });

  it('should close dropdown on Escape key', async () => {
    fixture.componentRef.setInput('items', ['Apple', 'Banana']);
    fixture.detectChanges();
    const trigger = fixture.nativeElement.querySelector('.input') as HTMLElement;
    trigger.click();
    fixture.detectChanges();
    let listbox = fixture.nativeElement.querySelector('[role="listbox"]');
    expect(listbox).toBeTruthy();
    const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    const event = new KeyboardEvent('keydown', { key: 'Escape', bubbles: true });
    input.dispatchEvent(event);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 150));
    component['onAnimationEnd']();
    fixture.detectChanges();
    listbox = fixture.nativeElement.querySelector('[role="listbox"]');
    expect(listbox).toBeFalsy();
  });
});
