import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, input, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Button } from 'app/components/button/button';
import { ReadActionCellRenderer, ReadActionCellRendererParams } from './read-action-cell-renderer';

@Component({
  selector: 'app-button',
  template: '<button>{{text()}}</button>',
  standalone: true,
})
class MockButton {
  text = input<string>('');
  color = input<string>('');
  size = input<string>('');
}

describe('ReadActionCellRenderer', () => {
  let component: ReadActionCellRenderer;
  let fixture: ComponentFixture<ReadActionCellRenderer>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ReadActionCellRenderer],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    })
      .overrideComponent(ReadActionCellRenderer, {
        remove: { imports: [Button] },
        add: { imports: [MockButton] },
      })
      .compileComponents();

    fixture = TestBed.createComponent(ReadActionCellRenderer);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();
    expect(component).toBeTruthy();
  });

  it('should show button when notification is unread', () => {
    const params = {
      data: { id: 1, readTimeUtc: null },
      onMarkAsRead: vi.fn(),
    } as unknown as ReadActionCellRendererParams;

    component.agInit(params);
    fixture.detectChanges();

    const button = fixture.nativeElement.querySelector('app-button');
    expect(button).toBeTruthy();
  });

  it('should hide button when notification is read', () => {
    const params = {
      data: { id: 1, readTimeUtc: 1734261600000 },
      onMarkAsRead: vi.fn(),
    } as unknown as ReadActionCellRendererParams;

    component.agInit(params);
    fixture.detectChanges();

    const button = fixture.nativeElement.querySelector('app-button');
    expect(button).toBeFalsy();
  });

  it('should call onMarkAsRead callback when button is clicked', () => {
    const onMarkAsReadSpy = vi.fn();
    const params = {
      data: { id: 123, readTimeUtc: null },
      onMarkAsRead: onMarkAsReadSpy,
    } as unknown as ReadActionCellRendererParams;

    component.agInit(params);
    fixture.detectChanges();

    const button = fixture.nativeElement.querySelector('app-button');
    button.click();

    expect(onMarkAsReadSpy).toHaveBeenCalledWith(123);
  });

  it('should update state on refresh', () => {
    const params = {
      data: { id: 1, readTimeUtc: null },
      onMarkAsRead: vi.fn(),
    } as unknown as ReadActionCellRendererParams;

    component.agInit(params);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-button')).toBeTruthy();

    const newParams = {
      data: { id: 1, readTimeUtc: 1734261600000 },
      onMarkAsRead: vi.fn(),
    } as unknown as ReadActionCellRendererParams;

    component.refresh(newParams);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-button')).toBeFalsy();
  });
});
