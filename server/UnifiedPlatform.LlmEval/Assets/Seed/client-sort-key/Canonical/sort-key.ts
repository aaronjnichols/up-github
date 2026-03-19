export function sortByFields(items, fields) {
  return [...items].sort((a, b) => compareByFields(a, b, fields));
}

export function compareByFields(a, b, fields) {
  for (const field of fields) {
    const direction = field.direction === 'asc' ? 1 : -1;
    let comparison = 0;

    if (typeof a[field.key] === 'string' && typeof b[field.key] === 'string') {
      comparison = a[field.key].localeCompare(b[field.key]);
    } else if (a[field.key] > b[field.key]) {
      comparison = 1;
    } else if (a[field.key] < b[field.key]) {
      comparison = -1;
    }

    if (comparison === 0) {
      continue;
    }

    return comparison * direction;
  }

  return 0;
}
