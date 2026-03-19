import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { Banner } from './banner';

describe('Banner', () => {
  let component: Banner;
  let fixture: ComponentFixture<Banner>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Banner],
    }).compileComponents();

    fixture = TestBed.createComponent(Banner);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render the title and message', () => {
    throw new Error('not implemented');
  });

  it('should hide the message when not provided', () => {
    throw new Error('not implemented');
  });

  it('should emit when dismiss is clicked', () => {
    throw new Error('not implemented');
  });

  it('should render the icon when provided', () => {
    throw new Error('not implemented');
  });
});
