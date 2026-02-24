import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { TextArea } from 'app/components/textarea/textarea';
import { FeedbackService } from 'app/modules/feedback/services/feedback.service';
import { ElementIdService } from 'app/services/element-id-service';

@Component({
  selector: 'app-nav-bar',
  imports: [Button, Modal, Icon, ReactiveFormsModule, TextArea],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nav
      class="sticky top-0 z-10 flex h-[65px] items-center gap-4 border-b border-base-200 bg-base-100 p-4 shadow-md"
      role="navigation"
      aria-label="Page Navigation">
      <h1 class="truncate">{{ pageTitle() }}</h1>
      <div class="flex items-center gap-2">
        <ng-content />
      </div>
      <div class="ml-auto flex gap-2">
        @if (showFeedback()) {
          <button
            class="btn btn-circle btn-ghost"
            [title]="feedbackText()"
            (click)="gatherFeedback()">
            <app-icon iconCode="chat" />
          </button>
        }
        @if (showHelp()) {
          <button
            class="btn btn-circle btn-ghost"
            [title]="helpText()"
            (click)="helpRequested.emit()">
            <app-icon iconCode="help" />
          </button>
        }
      </div>
    </nav>

    @if (showFeedback()) {
      <app-modal [(visible)]="gatheringFeedback">
        @if (feedbackSubmissionSuccess()) {
          <div class="flex flex-col items-center gap-4 py-8">
            <app-icon iconCode="check_circle" class="text-6xl text-success" />
            <div class="text-center">
              <h2 class="text-lg font-semibold">Thank you!</h2>
              <p class="text-base-content/70">Your feedback has been received.</p>
            </div>
          </div>
        } @else if (feedbackSubmissionError()) {
          <div class="alert alert-error">
            <app-icon iconCode="error" />
            <div>
              <h3 class="font-semibold">Failed to submit feedback</h3>
              <p class="text-sm">{{ feedbackSubmissionError() }}</p>
            </div>
          </div>
          <ng-template #footer>
            <div class="flex justify-end gap-2">
              <app-button
                type="button"
                text="Retry"
                color="Primary"
                [disabled]="isSubmittingFeedback()"
                (click)="onSubmitFeedback()" />
              <app-button
                type="button"
                text="Close"
                color="Ghost"
                [disabled]="isSubmittingFeedback()"
                (click)="closeFeedbackModal()" />
            </div>
          </ng-template>
        } @else {
          <form
            [attr.id]="feedbackFormId"
            [formGroup]="feedbackForm"
            (ngSubmit)="onSubmitFeedback()"
            class="flex flex-col gap-4">
            <div>
              <h2 class="text-lg font-semibold">Give us some feedback</h2>
              <p class="text-base-content/70">We would love to hear from you!</p>
              <p class="mt-2 text-sm text-base-content/60">
                Is this data incorrect? What can be improved? What should we build next?
              </p>
            </div>
            <app-textarea
              [formControl]="feedbackForm.controls.feedback"
              placeholder="Share your feedback..."
              label="Feedback" />
            <ng-template #footer>
              <div class="flex justify-end gap-2">
                <app-button
                  type="button"
                  text="Cancel"
                  color="Ghost"
                  [disabled]="isSubmittingFeedback()"
                  (click)="closeFeedbackModal()" />
                <app-button
                  type="submit"
                  text="Submit"
                  color="Primary"
                  [disabled]="feedbackForm.invalid || isSubmittingFeedback()"
                  [form]="feedbackFormId" />
              </div>
            </ng-template>
          </form>
        }
      </app-modal>
    }
  `,
})
export class NavBar {
  private readonly elementIdService = inject(ElementIdService);
  private readonly feedbackService = inject(FeedbackService);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);

  pageTitle = input.required<string>();
  showFeedback = input(true);
  feedbackText = input('Send feedback about this page');
  showHelp = input(false);
  helpText = input('Launch the interactive tour for this page');

  protected readonly helpRequested = output<void>();
  protected readonly gatheringFeedback = signal(false);
  protected readonly isSubmittingFeedback = signal(false);
  protected readonly feedbackSubmissionSuccess = signal(false);
  protected readonly feedbackSubmissionError = signal('');
  protected readonly feedbackFormId = this.elementIdService.generateId();
  protected readonly feedbackForm = this.fb.group({
    feedback: this.fb.control('', [
      Validators.required,
      Validators.minLength(10),
      Validators.maxLength(4000),
    ]),
  });

  protected gatherFeedback() {
    this.gatheringFeedback.set(true);
  }

  protected closeFeedbackModal() {
    this.gatheringFeedback.set(false);
    this.feedbackForm.reset();
    this.feedbackSubmissionSuccess.set(false);
    this.feedbackSubmissionError.set('');
  }

  protected onSubmitFeedback() {
    if (this.feedbackForm.invalid) return;

    const currentRoute = this.router.url.replaceAll('/', '');
    const feedbackContent = this.feedbackForm.value.feedback?.toString() ?? '';
    this.isSubmittingFeedback.set(true);
    this.feedbackSubmissionError.set('');

    this.feedbackService
      .submitFeedback({ route: currentRoute, feedback: feedbackContent })
      .subscribe({
        next: () => {
          this.isSubmittingFeedback.set(false);
          this.feedbackSubmissionSuccess.set(true);
          this.feedbackForm.reset();
          setTimeout(() => {
            this.gatheringFeedback.set(false);
            this.feedbackSubmissionSuccess.set(false);
          }, 3000);
        },
        error: (err) => {
          this.isSubmittingFeedback.set(false);
          this.feedbackSubmissionError.set(
            err?.error?.message ?? 'An error occurred while submitting your feedback.',
          );
        },
      });
  }
}
