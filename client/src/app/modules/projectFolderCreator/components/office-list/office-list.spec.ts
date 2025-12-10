import { HttpClientTestingModule } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { OfficeListComponent } from 'app/modules/projectFolderCreator/components/office-list/office-list';
import { OfficeViewModel } from 'app/modules/projectFolderCreator/viewmodels/office.view-model';

describe('OfficeListComponent', () => {
  let component: OfficeListComponent;
  let fixture: ComponentFixture<OfficeListComponent>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule, OfficeListComponent],
    });

    fixture = TestBed.createComponent(OfficeListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('initializes empty list', () => {
    expect(component['offices']()).toEqual([]);
  });

  it('should emit add event when add button is clicked', () => {
    const addSpy = jasmine.createSpy('add');
    component.add.subscribe(addSpy);

    const addButton = fixture.nativeElement.querySelector('app-button');
    addButton.click();

    expect(addSpy).toHaveBeenCalled();
  });

  it('should emit edit event with office when edit button is clicked', () => {
    const mockOffice: OfficeViewModel = {
      id: 1,
      name: 'Test Office',
    };

    fixture.componentRef.setInput('items', [mockOffice]);
    fixture.detectChanges();

    const editSpy = jasmine.createSpy('edit');
    component.edit.subscribe(editSpy);

    const editButton = fixture.nativeElement.querySelector('app-button[text="Edit"]');
    editButton?.click();

    expect(editSpy).toHaveBeenCalledWith(mockOffice);
  });

  it('should emit delete event with office when delete button is clicked', () => {
    const mockOffice: OfficeViewModel = {
      id: 1,
      name: 'Test Office',
    };

    fixture.componentRef.setInput('items', [mockOffice]);
    fixture.detectChanges();

    const deleteSpy = jasmine.createSpy('delete');
    component.delete.subscribe(deleteSpy);

    const deleteButton = fixture.nativeElement.querySelector('app-button[text="Delete"]');
    deleteButton?.click();

    expect(deleteSpy).toHaveBeenCalledWith(mockOffice);
  });

  it('should display empty state when no offices are provided', () => {
    fixture.componentRef.setInput('items', []);
    fixture.detectChanges();

    const emptyState = fixture.nativeElement.querySelector('.card-body p');
    expect(emptyState?.textContent).toContain('No offices found');
  });

  it('should display offices in grid when offices are provided', () => {
    const mockOffices: OfficeViewModel[] = [
      { id: 1, name: 'Office 1' },
      { id: 2, name: 'Office 2' },
    ];

    fixture.componentRef.setInput('items', mockOffices);
    fixture.detectChanges();

    const cards = fixture.nativeElement.querySelectorAll('.card');
    expect(cards.length).toBe(2);
  });
});
