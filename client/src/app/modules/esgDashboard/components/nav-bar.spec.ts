import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { EsgDashboardNavBar } from './nav-bar';

describe('EsgDashboardNavBar', () => {
  let fixture: ComponentFixture<EsgDashboardNavBar>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EsgDashboardNavBar],
      providers: [provideRouter([]), provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(EsgDashboardNavBar);
    fixture.componentRef.setInput('isAdmin', true);
    fixture.detectChanges();
  });

  it('should use the corporate sustainability dashboard title', () => {
    const navBar = fixture.debugElement.query(By.directive(NavBar)).componentInstance as NavBar;

    expect(navBar.pageTitle()).toBe('Corporate Sustainability Dashboard');
  });

  it('should render the canonical home and admin links', () => {
    const links = fixture.debugElement
      .queryAll(By.directive(NavBarItemInternalLink))
      .map((debugElement) => debugElement.componentInstance as NavBarItemInternalLink);

    expect(links.map((link) => link.routerLink())).toEqual([
      '/corporate-sustainability-dashboard',
      '/corporate-sustainability-dashboard/admin',
    ]);
  });
});
