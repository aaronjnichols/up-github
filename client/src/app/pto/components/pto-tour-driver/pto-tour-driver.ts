import { Component, computed, inject, input, viewChild, WritableSignal } from '@angular/core';
import { TourDriver } from '../../../components/tour-driver/tour-driver';
import { Store } from '../../services/store';

@Component({
  selector: 'app-pto-tour-driver',
  imports: [TourDriver],
  template: `
    <app-tour-driver
      #tourDriver
      (highlighted)="tourStepHighlighted($event)"
      (deselected)="handleTourStepChange()"
      (destroyed)="handleTourDestroyed()"
      [config]="tourSteps()"
    />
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
      return {
        ...generalSteps,
        steps: [...generalSteps.steps, ...supervisorSteps],
      };
    } else {
      return generalSteps;
    }
  });

  startTour(): void {
    this.tourDriver().startTour();
  }

  tourStepHighlighted(index: number): void {
    const steps = this.tourSteps().steps;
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
    const steps = this.tourSteps().steps;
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

  getTourSteps(): {
    animate: boolean;
    showProgress: boolean;
    showButtons: string[];
    steps: {
      element?: string;
      popover: { title: string; description: string; side?: 'top' | 'bottom' | 'left' | 'right' };
      modalConfig?: {
        containerSelector: string;
        contentSelector: string;
        visibilitySignalSetter: (visible: boolean) => void;
      };
    }[];
  } {
    const buttonId = this.newPTORequestButtonId() ? `#${this.newPTORequestButtonId()}` : undefined;
    return {
      animate: true,
      showProgress: true,
      showButtons: ['next', 'previous', 'close'],
      steps: [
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
            title: 'Menu',
            description: 'Here, you can select from the available page views.',
            side: 'bottom',
          },
        },
        {
          element: '#status-legend',
          popover: {
            title: 'Status Colors',
            description: 'These colors indicate your PTO balance status relative to your target.',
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
              'This table shows your current pending PTO requests. You can edit or delete these requests before they are approved or denied by your manager. ' +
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
              'This table shows your upcoming, approved PTO requests. To see event details, click your name on the far left of the request row and a form window will appear. ' +
              'Attached files can be downloaded from this window.' +
              '</br></br>' +
              'Hover over dates to see the specific times of each event. The footer row sums the total upcoming PTO hours.',
            side: 'top',
          },
        },
        {
          element: '#historyTable',
          popover: {
            title: 'PTO History',
            description:
              'This table shows your PTO history, which has been verified by Vision data. The footer row sums the hours taken for each PTO category.',
            side: 'top',
          },
        },
        {
          element: buttonId,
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
              'Use this form to submit your PTO request. Select your dates and times, add any notes, and submit.',
            side: 'left',
          },
          modalConfig: {
            containerSelector: '#new-request-modal-container',
            contentSelector: '#new-request-modal',
            visibilitySignalSetter: (visible: boolean) => this.formVisible()!.set(visible),
          },
        },
      ],
    };
  }
  private getSupervisorTourSteps(): {
    element?: string;
    popover: { title: string; description: string; side?: 'top' | 'bottom' | 'left' | 'right' };
    modalConfig?: {
      containerSelector: string;
      contentSelector: string;
      visibilitySignalSetter: (visible: boolean) => void;
    };
  }[] {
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
