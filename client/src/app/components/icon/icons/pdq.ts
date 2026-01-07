import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-icon-pdq',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg aria-hidden="true" viewBox="0 0 24 24" width="24" height="24">
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32">
        <g fill="currentColor" clip-path="url(#a)">
          <path d="M20 24h-8v8h8zM20 0h-8v8h8z" />
          <path
            d="M32 0h-8v10a2 2 0 0 1-2 2H10a2 2 0 0 1-2-2V0H0v10a9.96 9.96 0 0 0 2 6 9.96 9.96 0 0 0-2 6v10h8V22a2 2 0 0 1 2-2h12a2 2 0 0 1 2 2v10h8V22a9.96 9.96 0 0 0-2-6 9.96 9.96 0 0 0 2-6z" />
        </g>
        <defs>
          <clipPath id="a">
            <path fill="currentColor" d="M0 0h32v32H0z" />
          </clipPath>
        </defs>
      </svg>
    </svg>
  `,
})
export class PDQIcon {}
