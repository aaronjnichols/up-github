import { ChangeDetectionStrategy, Component, OnInit, signal } from '@angular/core';
import { Button } from '../../components/button/button';
import { TourDriver } from '../../components/tour-driver/tour-driver';
import { TourConfig } from '../../services/tour-service/tour-service';

@Component({
  selector: 'app-home-index',
  imports: [Button, TourDriver],
  host: {
    class: 'h-full w-full flex flex-col relative',
  },
  template: ` <app-button
      (click)="isShowingTour.set(true)"
      [id]="'help-tour-button'"
      icon="help"
      text=""
      title="View Help Tour"
      classes="btn-ghost btn-circle absolute top-4 right-4 z-10"
    />

    <div class="flex flex-col justify-center items-center h-full relative px-8">
      <div class="text-center space-y-6 animate-fade-in">
        <div class="space-y-2">
          <h1
            class="lg:text-2xl! xl:text-7xl! 2xl:text-9xl! font-bold bg-linear-to-r from-primary to-secondary bg-clip-text text-transparent"
          >
            Welcome to the Portal
          </h1>
          <p class="lg:text-xl xl:text-3xl text-base-content/70 max-w-2xl mx-auto">
            Your central hub for applications and tools
          </p>
        </div>
      </div>

      @if (isShowingTour()) {
        <app-tour-driver
          [config]="tourConfig"
          [autoPlay]="true"
          (destroyed)="isShowingTour.set(false)"
        />
      }
    </div>`,
  styles: `
    @keyframes fade-in {
      from {
        opacity: 0;
        transform: translateY(20px);
      }
      to {
        opacity: 1;
        transform: translateY(0);
      }
    }

    .animate-fade-in {
      animation: fade-in 0.6s ease-out;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomeIndex implements OnInit {
  protected isShowingTour = signal(false);
  protected tourConfig: TourConfig = {
    steps: [
      {
        popover: {
          title: 'Portal',
          description:
            'Welcome to the Portal! This brief tour will guide you through the main features.',
        },
      },
      {
        element: '#nav-items',
        popover: {
          title: 'Application Icons',
          description: 'Quickly swap between applications using their icons.',
        },
      },
      {
        element: '#drawer-toggle',
        popover: {
          title: 'Navigation Menu',
          description: 'Use the navigation menu button to view the full sidebar.',
        },
      },
      {
        element: '#theme-toggle',
        popover: {
          title: 'Theme Toggle',
          description: 'Toggle between light and dark themes.',
        },
      },
      {
        element: '#feedback-link',
        popover: {
          title: 'Feedback',
          description: 'Provide feedback to help us improve the Portal.',
        },
      },
      {
        element: '#help-tour-button',
        popover: {
          title: 'Help Tour',
          description: 'Click this button anytime to view the help tour again.',
        },
      },
    ],
  };

  ngOnInit(): void {
    const hasSeenTour = localStorage.getItem('hasSeenPortalTour');

    if (!hasSeenTour) {
      this.isShowingTour.set(true);
      localStorage.setItem('hasSeenPortalTour', 'true');
    }
  }
}
