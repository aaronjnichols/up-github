import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Drawer } from "./components/drawer/drawer";

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Drawer],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  protected readonly title = signal('unified-platform');
  sidenavOpen = signal(false);
}
