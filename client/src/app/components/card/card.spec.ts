import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Card } from './card';

describe('Card', () => {
  let component: Card;
  let fixture: ComponentFixture<Card>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Card],
    }).compileComponents();

    fixture = TestBed.createComponent(Card);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should have shadow-lg class by default', () => {
    const cardElement = fixture.nativeElement.querySelector('.rounded-lg');
    expect(cardElement.classList.contains('shadow-lg')).toBe(true);
  });

  it('should display title when provided', () => {
    fixture.componentRef.setInput('title', 'Test Title');
    fixture.detectChanges();
    const titleElement = fixture.nativeElement.querySelector('.text-lg');
    expect(titleElement.textContent).toBe('Test Title');
  });

  it('should not display header when no title provided', () => {
    const headerElement = fixture.nativeElement.querySelector('.border-b-2');
    expect(headerElement).toBeNull();
  });

  it('should apply transparent background for ghost type', () => {
    fixture.componentRef.setInput('type', 'ghost');
    fixture.detectChanges();
    const cardElement = fixture.nativeElement.querySelector('.rounded-lg');
    expect(cardElement.classList.contains('bg-transparent')).toBe(true);
    expect(cardElement.classList.contains('border-transparent')).toBe(true);
  });

  it('should apply transparent background for outlined type', () => {
    fixture.componentRef.setInput('type', 'outlined');
    fixture.detectChanges();
    const cardElement = fixture.nativeElement.querySelector('.rounded-lg');
    expect(cardElement.classList.contains('bg-transparent')).toBe(true);
  });

  it('should apply custom classes via classes input', () => {
    fixture.componentRef.setInput('classes', 'custom-class another-class');
    fixture.detectChanges();
    const cardElement = fixture.nativeElement.querySelector('.rounded-lg');
    expect(cardElement.classList.contains('custom-class')).toBe(true);
    expect(cardElement.classList.contains('another-class')).toBe(true);
  });
});
