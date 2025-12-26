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

  it('should have card and shadow-sm classes by default', () => {
    const cardElement = fixture.nativeElement.querySelector('.card');
    expect(cardElement).toBeTruthy();
    expect(cardElement.classList.contains('card')).toBe(true);
    expect(cardElement.classList.contains('shadow-sm')).toBe(true);
  });

  it('should display title when provided', () => {
    fixture.componentRef.setInput('title', 'Test Title');
    fixture.detectChanges();
    const titleElement = fixture.nativeElement.querySelector('.card-title');
    expect(titleElement.textContent).toBe('Test Title');
  });

  it('should not display title element when no title provided', () => {
    const titleElement = fixture.nativeElement.querySelector('.card-title');
    expect(titleElement).toBeNull();
  });

  it('should apply transparent background for ghost type', () => {
    fixture.componentRef.setInput('type', 'ghost');
    fixture.detectChanges();
    const cardElement = fixture.nativeElement.querySelector('.card');
    expect(cardElement.classList.contains('bg-transparent')).toBe(true);
    expect(cardElement.classList.contains('border-none')).toBe(true);
    expect(cardElement.classList.contains('shadow-none')).toBe(true);
  });

  it('should apply card-sm class when compact is true', () => {
    fixture.componentRef.setInput('compact', true);
    fixture.detectChanges();
    const cardElement = fixture.nativeElement.querySelector('.card');
    expect(cardElement.classList.contains('card-sm')).toBe(true);
  });

  it('should apply side class when side is true', () => {
    fixture.componentRef.setInput('side', true);
    fixture.detectChanges();
    const cardElement = fixture.nativeElement.querySelector('.card');
    expect(cardElement.classList.contains('card-side')).toBe(true);
  });

  it('should apply custom classes when provided', () => {
    fixture.componentRef.setInput('classes', 'custom-class another-class');
    fixture.detectChanges();
    const cardElement = fixture.nativeElement.querySelector('.card');
    expect(cardElement.classList.contains('custom-class')).toBe(true);
    expect(cardElement.classList.contains('another-class')).toBe(true);
  });
});
