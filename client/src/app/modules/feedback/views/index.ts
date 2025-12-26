import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { FeedbackService } from 'app/modules/feedback/services/feedback.service';
import { FeedbackSubmission } from 'app/modules/feedback/viewmodels/feedback-submission';

@Component({
  selector: 'app-feedback',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NavBar, PageComponent, ReactiveFormsModule, Button, Card, Icon],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar [pageTitle]="'Feedback & Ideas'" [showFeedback]="false" [showHelp]="false" />
      </ng-template>

      <div class="p-8">
        <div class="mx-auto max-w-2xl">
          @if (!submitSuccess()) {
            <app-card>
              <div class="space-y-6">
                <div>
                  <h2 class="mb-2 text-2xl font-bold">We Value Your Feedback</h2>
                  <p class="text-base-content-400">
                    Your insights help us improve and prioritize features that matter most to you.
                  </p>
                </div>

                <div>
                  <h3 class="mb-3 text-lg font-semibold">What we'd love to hear about:</h3>
                  <ul class="list-inside list-disc space-y-2 text-base-content-400">
                    <li>Features you'd like to see in future releases</li>
                    <li>Improvements to existing functionality</li>
                    <li>User experience suggestions</li>
                    <li>Performance or usability concerns</li>
                    <li>Any other ideas to enhance your workflow</li>
                  </ul>
                </div>

                <form [formGroup]="feedbackForm" (ngSubmit)="onSubmit()" class="space-y-4">
                  <div>
                    <label for="feedback" class="mb-2 block font-medium">Your Feedback</label>
                    <textarea
                      id="feedback"
                      formControlName="feedback"
                      class="textarea-bordered textarea h-40 w-full"
                      placeholder="Share your ideas and suggestions..."></textarea>
                    @if (feedbackControl.touched && feedbackControl.invalid) {
                      <p class="mt-2 text-sm text-error">Please provide your feedback</p>
                    }
                  </div>

                  <div class="flex justify-end gap-3">
                    <app-button
                      text="Submit"
                      type="submit"
                      color="Primary"
                      [disabled]="feedbackForm.invalid || isSubmitting()" />
                  </div>
                </form>

                @if (submitError()) {
                  <div class="alert alert-error">
                    <app-icon iconCode="error" />
                    <span>Failed to submit feedback. Please try again.</span>
                  </div>
                }
              </div>
            </app-card>
          } @else {
            <app-card>
              <div class="flex flex-col items-center space-y-6 py-4 text-center">
                <div
                  class="bg-opacity-10 flex h-20 w-20 items-center justify-center rounded-full bg-success">
                  <div>
                    <app-icon iconCode="check_circle" class="text-5xl! text-success-100" />
                  </div>
                </div>
                <div class="space-y-3">
                  <h2 class="text-3xl font-bold">Thank You!</h2>
                  <p class="text-lg text-base-content-200">
                    Your feedback has been submitted successfully.
                  </p>
                  <p class="text-base text-base-content-300">
                    We appreciate your insights and will review them carefully to continue improving
                    the platform.
                  </p>
                </div>
              </div>
            </app-card>
          }
        </div>
      </div>
    </app-page>
  `,
})
export class FeedbackView {
  private readonly feedbackService = inject(FeedbackService);

  protected readonly feedbackForm = new FormGroup({
    feedback: new FormControl('', [Validators.required, Validators.minLength(10)]),
  });

  protected readonly isSubmitting = signal(false);
  protected readonly submitSuccess = signal(false);
  protected readonly submitError = signal(false);

  protected get feedbackControl() {
    return this.feedbackForm.get('feedback')!;
  }

  protected onSubmit(): void {
    if (this.feedbackForm.valid) {
      this.feedbackForm.disable();
      this.isSubmitting.set(true);
      this.submitError.set(false);

      const submission: FeedbackSubmission = {
        route: 'feedback',
        feedback: this.feedbackForm.value.feedback!,
      };

      this.feedbackService.submitFeedback(submission).subscribe({
        next: () => {
          this.submitSuccess.set(true);
          this.isSubmitting.set(false);
        },
        error: () => {
          this.submitError.set(true);
          this.isSubmitting.set(false);
          this.feedbackForm.enable();
          setTimeout(() => this.submitError.set(false), 3000);
        },
      });
    }
  }

  protected onCancel(): void {
    this.feedbackForm.reset();
  }
}
