import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from '../../components/button/button';
import { Icon } from '../../components/icon/icon';
import { NavBar } from '../../components/nav-bar/nav-bar';
import { PageComponent } from '../../components/page/page';
import { FeedbackService } from '../services/feedback.service';
import { FeedbackSubmission } from '../viewmodels/feedback-submission';

@Component({
  selector: 'app-feedback',
  imports: [NavBar, PageComponent, ReactiveFormsModule, Button, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar [pageTitle]="'Feedback & Ideas'" [showFeedback]="false" [showHelp]="false" />
      </ng-template>

      <div class="p-8">
        <div class="max-w-2xl mx-auto">
          @if (!submitSuccess()) {
            <div class="card bg-base-200 shadow-xl p-8 mb-8">
              <div class="space-y-6">
                <div>
                  <h2 class="text-2xl font-bold mb-2">We Value Your Feedback</h2>
                  <p class="text-base-content-400">
                    Your insights help us improve and prioritize features that matter most to you.
                  </p>
                </div>

                <div>
                  <h3 class="text-lg font-semibold mb-3">What we'd love to hear about:</h3>
                  <ul class="list-disc list-inside space-y-2 text-base-content-400">
                    <li>Features you'd like to see in future releases</li>
                    <li>Improvements to existing functionality</li>
                    <li>User experience suggestions</li>
                    <li>Performance or usability concerns</li>
                    <li>Any other ideas to enhance your workflow</li>
                  </ul>
                </div>

                <form [formGroup]="feedbackForm" (ngSubmit)="onSubmit()" class="space-y-4">
                  <div>
                    <label for="feedback" class="block mb-2 font-medium">Your Feedback</label>
                    <textarea
                      id="feedback"
                      formControlName="feedback"
                      class="textarea textarea-bordered w-full h-40"
                      placeholder="Share your ideas and suggestions..."
                    ></textarea>
                    @if (feedbackControl.touched && feedbackControl.invalid) {
                      <p class="text-error text-sm mt-2">Please provide your feedback</p>
                    }
                  </div>

                  <div class="flex justify-end gap-3">
                    <app-button
                      text="Submit"
                      type="submit"
                      color="Primary"
                      [disabled]="feedbackForm.invalid || isSubmitting()"
                    />
                  </div>
                </form>

                @if (submitError()) {
                  <div class="alert alert-error">
                    <app-icon iconCode="error" />
                    <span>Failed to submit feedback. Please try again.</span>
                  </div>
                }
              </div>
            </div>
          } @else {
            <div class="card bg-base-200 shadow-xl p-12 mb-8">
              <div class="flex flex-col items-center text-center space-y-6">
                <div
                  class="w-20 h-20 rounded-full bg-success bg-opacity-10 flex items-center justify-center"
                >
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
            </div>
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
