import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  viewChild,
  WritableSignal,
} from '@angular/core';
import { TourDriver } from 'app/components/tour-driver/tour-driver';
import { Store } from 'app/modules/pto/services/store';
import { TourConfig, TourStep } from 'app/services/tour-service/tour-service';

@Component({
  selector: 'app-pto-tour-driver',
  imports: [TourDriver],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-tour-driver
      #tourDriver
      (highlighted)="tourStepHighlighted($event)"
      (deselected)="handleTourStepChange()"
      (destroyed)="handleTourDestroyed()"
      [config]="tourConfig()" />
  `,
})
export class PTOTourDriver {
  private readonly store = inject(Store);

  tourDriver = viewChild.required<TourDriver>('tourDriver');

  formVisible = input<WritableSignal<boolean>>();
  newPTORequestButtonId = input<string>('');

  private originalPopoverParent: HTMLElement | null = null;

  tourSteps = computed(() => {
    const generalSteps = this.getTourSteps();
    const supervisorSteps = this.getSupervisorTourSteps();
    if (this.store.isSupervisor() || this.store.isAdmin()) {
      return [...generalSteps, ...supervisorSteps];
    } else {
      return generalSteps;
    }
  });
  tourConfig = computed<TourConfig>(() => ({
    steps: this.tourSteps(),
  }));

  startTour(): void {
    this.tourDriver().startTour();
  }

  tourStepHighlighted(index: number): void {
    const steps = this.tourSteps();
    const step = steps[index];

    if (step && step.modalConfig) {
      const modalConfig = step.modalConfig;
      modalConfig.visibilitySignalSetter(true);
      const popover = document.querySelector('.driver-popover') as HTMLElement | null;
      const modalBox = document.querySelector(`${modalConfig.containerSelector} .modal-box`);

      if (popover && modalBox) {
        if (popover.parentElement !== modalBox) {
          this.originalPopoverParent = popover.parentElement;
          modalBox.appendChild(popover);
          popover.style.position = 'relative';
          popover.style.left = 'auto';
          popover.style.top = 'auto';
          popover.style.maxWidth = '100%';
          popover.style.margin = '1rem auto';
          popover.style.border = '.1rem solid #010101';
        }
      }
    }
  }

  handleTourStepChange(): void {
    const currentStepIndex = this.tourDriver().currentStepIndex();
    const steps = this.tourSteps();
    const deselectedStep = steps[currentStepIndex];
    if (deselectedStep?.modalConfig) {
      const modalConfig = deselectedStep.modalConfig;
      const popover = document.querySelector('.driver-popover') as HTMLElement | null;
      if (
        this.originalPopoverParent &&
        popover &&
        popover.parentElement !== this.originalPopoverParent
      ) {
        this.originalPopoverParent.appendChild(popover);
        this.originalPopoverParent = null;
      }
      modalConfig.visibilitySignalSetter(false);
    }
    if (this.formVisible()!() && !this.tourDriver().isActive()) {
      this.formVisible()!.set(false);
    }
  }

  handleTourDestroyed(): void {
    if (this.formVisible()!()) {
      this.formVisible()!.set(false);
    }
  }

  getTourSteps(): TourStep[] {
    return [
      {
        popover: {
          title: 'PTO Dashboard',
          description:
            'Welcome to your PTO Dashboard! This is where you can view and manage all your PTO requests.',
          side: 'bottom',
        },
      },
      {
        element: '#header',
        popover: {
          title: 'Navigation Menu',
          description: 'Here, you can move between the dashboard and calendar views.',
          side: 'bottom',
        },
      },
      {
        element: '#status-legend',
        popover: {
          title: 'Utilization Status Colors',
          description: 'These colors indicate your current utilization relative to your target.',
          side: 'right',
        },
      },
      {
        element: '#summaryTable',
        popover: {
          title: 'PTO Summary',
          description:
            'This table shows your current PTO summary. This data refreshes nightly from Deltek Vision so there may be small differences from the bi-weekly Time Analysis report.',
          side: 'top',
        },
      },
      {
        element: '#pendingTable',
        popover: {
          title: 'Pending PTO Requests',
          description:
            'This table shows your pending PTO requests. You can edit or delete these requests before they are approved or denied by your manager. ' +
            '</br></br>' +
            'To edit a request, click your name on the far left of the request row and a form window will appear. The footer row sums the total pending PTO hours.',
          side: 'top',
        },
      },
      {
        element: '#approvedTable',
        popover: {
          title: 'Approved PTO Requests',
          description:
            'This table shows your approved, upcoming PTO requests. Hover over dates to see the specific times of each event. The footer row sums the total upcoming PTO hours.',
          side: 'top',
        },
      },
      {
        element: '#historyTable',
        popover: {
          title: 'PTO History',
          description:
            'This table shows your PTO history, which has been verified by Vision timesheet data. The footer row sums the hours taken for each PTO category.',
          side: 'top',
        },
      },
      {
        element: this.newPTORequestButtonId() ? `#${this.newPTORequestButtonId()}` : undefined,
        popover: {
          title: 'Create PTO Request',
          description: 'Click here to create a new PTO request.',
          side: 'left',
        },
      },
      {
        element: '#new-request-modal',
        popover: {
          title: 'New PTO Request Form',
          description:
            'Use this form to submit your PTO request. Select your dates and times, add any notes or attachments (optional), and submit.',
          side: 'left',
        },
        modalConfig: {
          containerSelector: '#new-request-modal-container',
          contentSelector: '#new-request-modal',
          visibilitySignalSetter: (visible: boolean) => this.formVisible()!.set(visible),
        },
      },
    ];
  }
  private getSupervisorTourSteps(): TourStep[] {
    return [
      {
        element: '#downstream-toggle',
        popover: {
          title: 'Downstream data toggle',
          description:
            'Toggle between viewing data for only direct reports or including all downstream team members.',
          side: 'left',
        },
      },
    ];
  }
}
