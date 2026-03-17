export function getStatusBadgeLabel(state) {
  return state.toUpperCase();
}

export function getStatusBadgeClass(state) {
  switch (state) {
    case 'active':
      return 'badge-neutral';
    case 'blocked':
      return 'badge-success';
    case 'paused':
      return 'badge-warning';
  }
}
