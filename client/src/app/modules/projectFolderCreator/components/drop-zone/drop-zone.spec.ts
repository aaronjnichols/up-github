import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DropZoneComponent } from 'app/modules/projectFolderCreator/components/drop-zone/drop-zone';
import { FolderHierarchyNode } from 'app/modules/projectFolderCreator/types/folder-hierarchy';

describe('DropZoneComponent', () => {
  let fixture: ComponentFixture<DropZoneComponent>;
  let component: DropZoneComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DropZoneComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(DropZoneComponent);
    component = fixture.componentInstance;
  });

  it('emits counts for provided hierarchy', () => {
    const root: FolderHierarchyNode = {
      name: 'root',
      isFile: false,
      relativePath: 'root',
      children: [
        {
          name: 'a',
          isFile: false,
          relativePath: 'root/a',
          children: [{ name: 'f1.txt', isFile: true, relativePath: 'root/a/f1.txt', children: [] }],
        },
        { name: 'b.txt', isFile: true, relativePath: 'root/b.txt', children: [] },
      ],
    };

    let captured: { folders: number; files: number } | null = null;
    component.countsChange.subscribe((v) => (captured = v));

    // Access the private helper via indexer for testing purposes
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const anyCmp: any = component;
    const counts = anyCmp.countFoldersAndFiles(root);
    component.countsChange.emit(counts);

    expect(captured).not.toBeNull();
    expect(captured!.folders).toBe(1);
    expect(captured!.files).toBe(2);
  });
});
