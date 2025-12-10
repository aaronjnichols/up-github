import { HttpClientTestingModule } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ReactiveFormsModule } from '@angular/forms';
import { OfficeFormComponent } from 'app/modules/projectFolderCreator/components/office-form/office-form';

describe('OfficeFormComponent', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule, ReactiveFormsModule, OfficeFormComponent],
    });
  });

  it('disables submit when form invalid', () => {
    const fixture = TestBed.createComponent(OfficeFormComponent);
    fixture.detectChanges();
    const comp = fixture.componentInstance;
    expect(comp['form'].invalid).toBeTrue();
  });

  it('enables submit when name provided', () => {
    const fixture = TestBed.createComponent(OfficeFormComponent);
    fixture.detectChanges();
    const comp = fixture.componentInstance;
    comp['form'].patchValue({ name: 'HQ' });
    expect(comp['form'].valid).toBeTrue();
  });
});
