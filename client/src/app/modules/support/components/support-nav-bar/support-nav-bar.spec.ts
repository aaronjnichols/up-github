import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SupportNavBar } from './support-nav-bar';

describe('SupportNavBar', () => {
  let component: SupportNavBar;
  let fixture: ComponentFixture<SupportNavBar>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SupportNavBar],
      providers: [provideZonelessChangeDetection(), provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(SupportNavBar);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render navigation bar with page title', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('app-nav-bar')).toBeTruthy();
  });

  it('should show support center link', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const links = compiled.querySelectorAll('app-nav-bar-item-internal-link');
    expect(links.length).toBeGreaterThan(0);
  });

  it('should show admin links when isAdmin is true', () => {
    fixture.componentRef.setInput('isAdmin', true);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const links = compiled.querySelectorAll('app-nav-bar-item-internal-link');
    expect(links.length).toBeGreaterThan(1); // Should have support center + admin links
  });

  it('should hide admin links when isAdmin is false', () => {
    fixture.componentRef.setInput('isAdmin', false);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const links = compiled.querySelectorAll('app-nav-bar-item-internal-link');
    expect(links.length).toBe(1); // Should only have support center link
  });
});
