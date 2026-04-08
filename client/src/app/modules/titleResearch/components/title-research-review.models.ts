import { FormArray, FormControl, FormGroup } from '@angular/forms';
import { formatTitleResearchRecordDate } from '../utils/title-research-format';
import { TitleResearchRecord } from '../viewmodels/title-research-request';

export type TitleResearchFieldKey =
  | 'instrument'
  | 'book'
  | 'page'
  | 'reception'
  | 'document_date'
  | 'filing_date'
  | 'grantor'
  | 'grantee'
  | 'legal_description'
  | 'comments';

export type TitleResearchRecordForm = FormGroup<{
  instrument: FormControl<string>;
  book: FormControl<string>;
  page: FormControl<string>;
  reception: FormControl<string>;
  document_date: FormControl<string>;
  filing_date: FormControl<string>;
  grantor: FormControl<string>;
  grantee: FormControl<string>;
  legal_description: FormControl<string>;
  comments: FormControl<string>;
}>;

export type TitleResearchRecordsForm = FormGroup<{
  records: FormArray<TitleResearchRecordForm>;
}>;

export type TitleResearchFieldDefinition = {
  key: TitleResearchFieldKey;
  label: string;
  multiline?: boolean;
  rows?: number;
  placeholder?: string;
};

export const titleResearchFieldDefinitions: readonly TitleResearchFieldDefinition[] = [
  { key: 'instrument', label: 'Instrument' },
  { key: 'book', label: 'Book' },
  { key: 'page', label: 'Page' },
  { key: 'reception', label: 'Reception' },
  { key: 'document_date', label: 'Document Date', placeholder: 'M/D/YYYY' },
  { key: 'filing_date', label: 'Filing Date', placeholder: 'M/D/YYYY' },
  { key: 'grantor', label: 'Grantor' },
  { key: 'grantee', label: 'Grantee' },
  { key: 'legal_description', label: 'Legal Description', multiline: true, rows: 4 },
  { key: 'comments', label: 'Comments', multiline: true, rows: 3 },
];

export function createTitleResearchRecordGroup(
  record: TitleResearchRecord,
): TitleResearchRecordForm {
  return new FormGroup({
    instrument: new FormControl(record.instrument ?? '', { nonNullable: true }),
    book: new FormControl(record.book ?? '', { nonNullable: true }),
    page: new FormControl(record.page ?? '', { nonNullable: true }),
    reception: new FormControl(record.reception ?? '', { nonNullable: true }),
    document_date: new FormControl(formatTitleResearchRecordDate(record.document_date), {
      nonNullable: true,
    }),
    filing_date: new FormControl(formatTitleResearchRecordDate(record.filing_date), {
      nonNullable: true,
    }),
    grantor: new FormControl(record.grantor ?? '', { nonNullable: true }),
    grantee: new FormControl(record.grantee ?? '', { nonNullable: true }),
    legal_description: new FormControl(record.legal_description ?? '', { nonNullable: true }),
    comments: new FormControl(record.comments ?? '', { nonNullable: true }),
  });
}
