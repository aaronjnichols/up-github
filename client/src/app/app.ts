import { Component, inject, OnInit, signal } from '@angular/core';
import { CurrentUserService } from './services/current-user/current-user-service';
import { Drawer } from "./components/drawer/drawer";
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Drawer],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);

  protected readonly title = signal('unified-platform');
  sidenavOpen = signal(false);
  navItems = signal<{ title: string; href: string }[]>([]);

  ngOnInit() {
    this.currentUserService.getUserNav().subscribe(
      { next: (nav) => { this.navItems.set(nav.navItems.map(item => ({ title: item.name, href: item.address }))); } }
    );
  }
}
