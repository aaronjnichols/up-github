import { Routes } from '@angular/router';
import { BoardCanvas } from './views/board-canvas/board-canvas';
import { BoardList } from './views/board-list/board-list';

export const whiteboardRoutes: Routes = [
  { path: '', component: BoardList },
  { path: ':id', component: BoardCanvas },
];
