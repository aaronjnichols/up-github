import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Avatar } from './avatar';

describe('Avatar', () => {
  let component: Avatar;
  let fixture: ComponentFixture<Avatar>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Avatar],
    }).compileComponents();

    fixture = TestBed.createComponent(Avatar);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.componentRef.setInput('displayName', 'Andy May');
    fixture.detectChanges();
    expect(component).toBeTruthy();
  });

  it('should render initials when photo is missing', () => {
    fixture.componentRef.setInput('displayName', 'Andy May');
    fixture.componentRef.setInput('photoUrl', null);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent.trim();
    expect(text).toContain('AM');
  });

  it('should render photo when photoUrl is provided', () => {
    fixture.componentRef.setInput('displayName', 'Andy May');
    fixture.componentRef.setInput('photoUrl', 'https://example.com/photo.jpg');
    fixture.detectChanges();

    const image = fixture.nativeElement.querySelector('img');
    expect(image).toBeTruthy();
  });

  it('should fallback to initials when image fails to load', () => {
    fixture.componentRef.setInput('displayName', 'Andy May');
    fixture.componentRef.setInput('photoUrl', 'https://example.com/photo.jpg');
    fixture.detectChanges();

    const image = fixture.nativeElement.querySelector('img');
    image.dispatchEvent(new Event('error'));
    fixture.detectChanges();

    const fallbackText = fixture.nativeElement.textContent.trim();
    expect(fixture.nativeElement.querySelector('img')).toBeFalsy();
    expect(fallbackText).toContain('AM');
  });
});
