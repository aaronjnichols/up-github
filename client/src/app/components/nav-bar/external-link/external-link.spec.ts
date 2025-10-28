import { Component, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { NavBar } from '../nav-bar';
import { NavBarItemExternalLink } from './external-link';

@Component({
  selector: 'app-test-host',
  imports: [NavBar, NavBarItemExternalLink],
  template: `
    <app-nav-bar pageTitle="Test">
      <app-nav-bar-item-external-link externalLink="https://example.com" title="Test Link" />
    </app-nav-bar>
  `,
})
class TestHostComponent {}

describe('NavBarItemExternalLink', () => {
  let component: NavBarItemExternalLink;
  let fixture: ComponentFixture<TestHostComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TestHostComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TestHostComponent);
    fixture.detectChanges();

    const debugElement = fixture.debugElement.query(
      (el) => el.componentInstance instanceof NavBarItemExternalLink,
    );
    component = debugElement?.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
