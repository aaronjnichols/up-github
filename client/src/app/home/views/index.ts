import { ChangeDetectionStrategy, Component, OnInit, signal } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { TourDriver } from 'app/components/tour-driver/tour-driver';
import { TourConfig } from 'app/services/tour-service/tour-service';

@Component({
  selector: 'app-home-index',
  imports: [Button, TourDriver, Icon],
  host: {
    class: 'h-full w-full flex flex-col relative overflow-hidden bg-base-100',
  },
  template: `
    <app-button
      (click)="isShowingTour.set(true)"
      [id]="'help-tour-button'"
      icon="help"
      text=""
      title="View Help Tour"
      classes="btn-ghost btn-circle absolute top-4 right-4 z-20" />

    <div class="relative z-10 flex h-full flex-col items-center overflow-y-auto px-8 py-12">
      <div class="animate-fade-in flex h-full w-full max-w-6xl flex-col justify-between space-y-16">
        <div class="flex items-center justify-center space-x-12">
          <a
            href="https://atwell.com"
            target="_blank"
            rel="noopener noreferrer"
            class="flex h-24 items-center md:h-32">
            <img src="/atwell-color.png" alt="Atwell Logo" class="h-full object-contain" />
          </a>
          <div class="h-24 border-l-2 border-atwell-light-blue md:h-32"></div>
          <a
            href="https://scsbuild.com"
            target="_blank"
            rel="noopener noreferrer"
            class="flex h-24 items-center md:h-32">
            <img src="/scs-color.png" alt="SCS Logo" class="h-full object-contain" />
          </a>
          <div class="h-24 border-l-2 border-atwell-light-blue md:h-32"></div>
          <a
            href="https://www.rviplanning.com"
            target="_blank"
            rel="noopener noreferrer"
            class="flex h-24 items-center md:h-32">
            <img src="/rvi-color.png" alt="RVI Logo" class="h-full object-contain" />
          </a>
        </div>

        <div class="space-y-8 pt-12 text-center">
          <div class="space-y-6">
            <h1
              class="bg-linear-to-r from-primary to-secondary bg-clip-text font-bold text-transparent lg:text-5xl! xl:text-6xl! 2xl:text-7xl!">
              Welcome to the Portal
            </h1>
            <p class="mx-auto max-w-3xl text-xl font-medium text-base-content/60 md:text-2xl">
              Your central hub for resources and tools.
            </p>
          </div>
        </div>

        <div class="grid grid-cols-1 gap-6 md:grid-cols-3">
          <div
            class="group card border border-base-300 bg-base-200/50 backdrop-blur-sm transition-all duration-300 hover:border-primary/50">
            <div class="card-body p-8">
              <div
                class="mb-4 flex h-12 w-12 items-center justify-center rounded-lg bg-primary/10 transition-transform group-hover:scale-110">
                <app-icon iconCode="search" class="text-primary" />
              </div>
              <h3 class="card-title">Internal Tools</h3>
              <p class="text-base-content/70">
                Quickly find and access tools built for internal use.
              </p>
            </div>
          </div>

          <div
            class="group card border border-base-300 bg-base-200/50 backdrop-blur-sm transition-all duration-300 hover:border-primary/50">
            <div class="card-body p-8">
              <div
                class="mb-4 flex h-12 w-12 items-center justify-center rounded-lg bg-secondary/10 transition-transform group-hover:scale-110">
                <app-icon iconCode="open_in_new" class="text-secondary" />
              </div>
              <h3 class="card-title">External Resources</h3>
              <p class="text-base-content/70">Access a list of external tools and resources.</p>
            </div>
          </div>

          <div
            class="group card border border-base-300 bg-base-200/50 backdrop-blur-sm transition-all duration-300 hover:border-primary/50">
            <div class="card-body p-8">
              <div
                class="mb-4 flex h-12 w-12 items-center justify-center rounded-lg bg-accent/10 transition-transform group-hover:scale-110">
                <app-icon iconCode="chat" class="text-accent" />
              </div>
              <h3 class="card-title">Built With You</h3>
              <p class="text-base-content/70">
                Provide feedback and suggestions for what we should build next.
              </p>
            </div>
          </div>
        </div>
      </div>

      @if (isShowingTour()) {
        <app-tour-driver
          [config]="tourConfig"
          [autoPlay]="true"
          (destroyed)="isShowingTour.set(false)" />
      }
    </div>
  `,
  styles: `
    @keyframes fade-in {
      from {
        opacity: 0;
        transform: translateY(30px);
      }
      to {
        opacity: 1;
        transform: translateY(0);
      }
    }

    .animate-fade-in {
      animation: fade-in 0.8s cubic-bezier(0.16, 1, 0.3, 1);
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
