import { ChangeDetectionStrategy, Component, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { NavBarItemInternalLink } from 'app/components/nav-bar/internal-link/internal-link';
import { NavBar } from 'app/components/nav-bar/nav-bar';

@Component({
  selector: 'app-test-host',
  imports: [NavBar, NavBarItemInternalLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-nav-bar pageTitle="Test">
      <app-nav-bar-item-internal-link routerLink="/test" title="Test Link" />
    </app-nav-bar>
  `,
})
class TestHostComponent {}

describe('NavBarItem', () => {
  let component: NavBarItemInternalLink;
  let fixture: ComponentFixture<TestHostComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestHostComponent],
      providers: [provideZonelessChangeDetection(), provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(TestHostComponent);
    fixture.detectChanges();

    const debugElement = fixture.debugElement.query(
      (el) => el.componentInstance instanceof NavBarItemInternalLink,
    );
    component = debugElement?.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
