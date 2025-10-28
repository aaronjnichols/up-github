import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';

import { PTORequest } from '../../pto/viewmodels/pto-request';
import { Table } from './table';

describe('Table', () => {
  let component: Table<PTORequest>;
  let fixture: ComponentFixture<Table<PTORequest>>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Table],
      providers: [
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Table<PTORequest>);
    fixture.componentRef.setInput('rowData', 'object[]');
    fixture.componentRef.setInput('columnDefs', 'ColDef[]');
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
