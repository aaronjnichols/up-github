import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Drawer } from './components/drawer/drawer';
import { IconCode } from './components/icon/icon';
import { Iframe } from './components/iframe/iframe';
import { CurrentUserService } from './services/current-user/current-user-service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Drawer, Iframe],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);

  protected readonly title = signal('unified-platform');
  sidenavOpen = signal(false);
  navItems = signal<{ title: string; href: string; iconCode: IconCode }[]>([]);
  username = signal<string>('');
  iframeUrl = signal<string>('');

  ngOnInit() {
    this.currentUserService.getUserNav().subscribe({
      next: (nav) => {
        this.navItems.set(
          nav.navItems.map((item) => ({
            title: item.name,
            href: item.address,
            iconCode: item.iconCode,
          })),
        );
      },
    });

    this.currentUserService.getUser().subscribe({
      next: (emp) => {
        this.username.set(emp.name.replace('AHI\\', '').toUpperCase());
      },
    });
  }
}
