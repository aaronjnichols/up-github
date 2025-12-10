import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { GridReadyEvent } from 'ag-grid-community';

import { Table } from 'app/components/table/table';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';

describe('Table', () => {
  let component: Table<PTORequest>;
  let fixture: ComponentFixture<Table<PTORequest>>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Table],
      providers: [provideZonelessChangeDetection()],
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

  it('should emit gridReady event when grid is ready', () => {
    const gridReadyEmitSpy = jasmine.createSpy('gridReadyEmit');
    component.gridReadyEvent.subscribe(gridReadyEmitSpy);

    const mockEvent = {
      api: {
        isDestroyed: () => false,
        forEachNodeAfterFilterAndSort: () => {
          /* no-op */
        },
      } as unknown,
      type: 'gridReady',
    } as GridReadyEvent<unknown>;

    component.gridReady(mockEvent);

    expect(gridReadyEmitSpy).toHaveBeenCalledWith(mockEvent);
  });
});
