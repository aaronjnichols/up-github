import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { DomSanitizer } from '@angular/platform-browser';

@Component({
  selector: 'app-iframe',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <iframe [src]="sanitizedUrl()" class="h-full w-full border-0" title="Embedded Content"></iframe>
  `,
})
export class Iframe {
  private readonly sanitizer = inject(DomSanitizer);
  src = input.required<string>();

  sanitizedUrl = computed(() => this.sanitizer.bypassSecurityTrustResourceUrl(this.src()));
}
