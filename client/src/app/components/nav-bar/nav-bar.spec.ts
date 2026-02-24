import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { FeedbackService } from 'app/modules/feedback/services/feedback.service';
import { of } from 'rxjs';

describe('NavBar', () => {
  let component: NavBar;
  let fixture: ComponentFixture<NavBar>;
  let feedbackServiceSpy: { submitFeedback: ReturnType<typeof vi.fn> };
  type NavBarTestAccess = {
    gatherFeedback: () => void;
    feedbackForm: {
      controls: {
        feedback: {
          setValue: (value: string) => void;
        };
      };
    };
  };

  beforeEach(async () => {
    feedbackServiceSpy = {
      submitFeedback: vi.fn().mockReturnValue(of(void 0)),
    };
    HTMLDialogElement.prototype.showModal = vi.fn();
    HTMLDialogElement.prototype.close = vi.fn();

    await TestBed.configureTestingModule({
      imports: [NavBar],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: Router,
          useValue: {
            url: '/project-folder-creator',
          },
        },
        {
          provide: FeedbackService,
          useValue: feedbackServiceSpy,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(NavBar);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('pageTitle', 'Test Title');
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display the title', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const titleElement = compiled.querySelector('h1');
    expect(titleElement?.textContent).toBe('Test Title');
  });

  it('should update title when input changes', () => {
    fixture.componentRef.setInput('pageTitle', 'New Title');
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    const titleElement = compiled.querySelector('h1');
    expect(titleElement?.textContent).toBe('New Title');
  });

  it('should submit feedback when submit button is clicked in modal', () => {
    const navBar = component as unknown as NavBarTestAccess;
    navBar.gatherFeedback();
    navBar.feedbackForm.controls.feedback.setValue('This is valid feedback');
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const submitButton = Array.from(compiled.querySelectorAll('button')).find(
      (button) => button.textContent?.trim() === 'Submit',
    ) as HTMLButtonElement | undefined;
    expect(submitButton).toBeTruthy();

    submitButton?.click();
    fixture.detectChanges();

    expect(feedbackServiceSpy.submitFeedback).toHaveBeenCalledTimes(1);
    expect(feedbackServiceSpy.submitFeedback).toHaveBeenCalledWith(
      expect.objectContaining({
        route: 'project-folder-creator',
        feedback: 'This is valid feedback',
      }),
    );
  });

  it('should associate submit button with the generated feedback form id', () => {
    const navBar = component as unknown as NavBarTestAccess;
    navBar.gatherFeedback();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const feedbackForm = compiled.querySelector('form.flex.flex-col.gap-4');
    const submitButton = Array.from(compiled.querySelectorAll('button')).find(
      (button) => button.textContent?.trim() === 'Submit',
    );

    expect(feedbackForm).toBeTruthy();
    expect(feedbackForm?.id).toBeTruthy();
    expect(submitButton?.getAttribute('form')).toBe(feedbackForm?.id);
  });
});
