import { Component, input, output, signal } from '@angular/core';
import { Icon } from '../icon/icon';
import { Modal } from '../modal/modal';

@Component({
  selector: 'app-nav-bar',
  imports: [Modal, Icon],
  template: `
    <nav
      class="flex items-center gap-4 p-4 border-b border-base-200 shadow-md sticky top-0 z-10 h-[65px]"
      role="navigation"
      aria-label="Page Navigation"
    >
      <h1 class="truncate">{{ pageTitle() }}</h1>
      <div class="flex items-center gap-2">
        <ng-content />
      </div>
      <div class="ml-auto flex gap-2">
        @if (showFeedback()) {
          <button
            class="btn btn-ghost btn-circle"
            [title]="feedbackText()"
            (click)="gatherFeedback()"
          >
            <app-icon iconCode="add_comment" />
          </button>
        }
        @if (showHelp()) {
          <button
            class="btn btn-ghost btn-circle"
            [title]="helpText()"
            (click)="helpRequested.emit()"
          >
            <app-icon iconCode="help" />
          </button>
        }
      </div>
    </nav>

    @if (showFeedback()) {
      <app-modal [(visible)]="gatheringFeedback">
        <h1>Give us some feedback</h1>
        <span>We would love to hear from you!</span>
        <p class="text-sm">
          Is this data incorrect? What can be improved? What should we build next?
        </p>
        <textarea class="my-2 textarea w-full"></textarea>
        <div class="flex justify-end gap-2">
          <button class="btn" (click)="gatheringFeedback.set(false)">Cancel</button>
          <button class="btn btn-primary">Submit</button>
        </div>
      </app-modal>
    }
  `,
})
export class NavBar {
  pageTitle = input.required<string>();
  showFeedback = input(true);
  feedbackText = input('Send feedback about this page');
  showHelp = input(false);
  helpText = input('Launch the interactive tour for this page');

  protected helpRequested = output<void>();

  protected gatheringFeedback = signal(false);

  gatherFeedback() {
    this.gatheringFeedback.set(true);
  }
}
