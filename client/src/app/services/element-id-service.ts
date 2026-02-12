import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ElementIdService {
  generateId(): string {
    return 'el' + Math.random().toString(36).slice(2, 9);
  }
}
